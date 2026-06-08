using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using VSCleaner.Models;

namespace VSCleaner.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly ProjectScanner _scanner = new();

        // --- 削除設定トグル ---
        [ObservableProperty]
        private bool _enableFolderCleanup = true;

        // 追加: プロジェクト名と同名のサブフォルダ削除設定
        [ObservableProperty]
        private bool _enableSameNameFolderCleanup = false;

        [ObservableProperty]
        private bool _enableFileCleanup = false;

        [ObservableProperty]
        private bool _useRecycleBin = true;

        [ObservableProperty]
        private bool _isIncludeMode = true;

        // --- テキスト設定 ---
        [ObservableProperty]
        private string _targetFoldersText = ".vs, x64, bin, obj, TestResults, Debug, Release";

        [ObservableProperty]
        private string _targetExtensionsText = ".obj, .pdb, .tlog, .log, .idb";

        // --- 状態管理 ---
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsNotBusy))]
        private bool _isBusy;

        public bool IsNotBusy => !IsBusy;

        [ObservableProperty]
        private int _progressValue;

        [ObservableProperty]
        private string _statusMessage = "待機中...";

        // --- コレクション ---
        public ObservableCollection<string> TargetPaths { get; } = new();
        public ObservableCollection<string> LogMessages { get; } = new();

        // --- コマンド ---

        [RelayCommand]
        private void SelectFolders()
        {
            var dialog = new OpenFolderDialog { Multiselect = true, Title = "プロジェクトフォルダを選択" };
            if (dialog.ShowDialog() == true)
            {
                foreach (var folder in dialog.FolderNames) AddPath(folder);
            }
        }

        [RelayCommand]
        private void ClearPaths()
        {
            TargetPaths.Clear();
            LogMessages.Clear();
            ProgressValue = 0;
            StatusMessage = "待機中...";
        }

        public void AddPath(string path)
        {
            if (Directory.Exists(path) && !TargetPaths.Contains(path)) TargetPaths.Add(path);
        }

        [RelayCommand]
        private async Task StartCleanupAsync()
        {
            if (TargetPaths.Count == 0) return;
            // いずれの削除対象も選択されていない場合は中断
            if (!EnableFolderCleanup && !EnableSameNameFolderCleanup && !EnableFileCleanup)
            {
                MessageBox.Show("クリーンアップ対象を少なくとも1つ選択してください。", "設定確認");
                return;
            }

            IsBusy = true;
            StatusMessage = "スキャン中...";
            ProgressValue = 0;
            LogMessages.Clear();

            var settings = new CleanupSettings
            {
                EnableFolderCleanup = EnableFolderCleanup,
                EnableSameNameFolderCleanup = EnableSameNameFolderCleanup, // 新機能の設定
                EnableFileCleanup = EnableFileCleanup,
                UseRecycleBin = UseRecycleBin,
                FilterMode = IsIncludeMode ? FilterMode.Include : FilterMode.Exclude,
                TargetFolders = ParseInput(TargetFoldersText),
                TargetExtensions = ParseInput(TargetExtensionsText, true)
            };

            var targets = await _scanner.ScanAsync(TargetPaths, settings);
            if (targets.Count == 0)
            {
                StatusMessage = "削除対象は見つかりませんでした。";
                IsBusy = false;
                return;
            }

            StatusMessage = $"実行中... (残り {targets.Count} 件)";
            for (int i = 0; i < targets.Count; i++)
            {
                var target = targets[i];
                var result = await Task.Run(() =>
                {
                    bool success;
                    string err;

                    if (Directory.Exists(target))
                    {
                        success = SafeDeleter.TryDeleteDirectoryBulk(target, settings.UseRecycleBin, out err);
                    }
                    else
                    {
                        success = SafeDeleter.TryDeleteFile(target, settings.UseRecycleBin, out err);
                    }
                    return (Success: success, ErrorMessage: err);
                });

                Application.Current.Dispatcher.Invoke(() =>
                {
                    if (result.Success)
                        LogMessages.Insert(0, $"[OK] {target}");
                    else
                        LogMessages.Insert(0, $"[NG] {target} - {result.ErrorMessage}");

                    ProgressValue = (int)((double)(i + 1) / targets.Count * 100);
                });
            }

            StatusMessage = "完了しました。";
            IsBusy = false;
        }

        private HashSet<string> ParseInput(string text, bool isExtension = false)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var parts = text.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var p in parts)
            {
                string entry = p;
                if (isExtension && !p.StartsWith(".")) entry = "." + p;
                set.Add(entry);
            }
            return set;
        }
    }
}