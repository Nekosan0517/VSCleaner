using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace VSCleaner.Models
{
    public class ProjectScanner
    {
        public async Task<List<string>> ScanAsync(IEnumerable<string> rootPaths, CleanupSettings settings)
        {
            var targets = new List<string>();

            foreach (var rootPath in rootPaths)
            {
                if (!Directory.Exists(rootPath)) continue;

                // プロジェクトフォルダ自体の名前を取得 (例: "Game")
                // 末尾のスラッシュを考慮して名前を抽出する
                string projectName = Path.GetFileName(rootPath.TrimEnd(Path.DirectorySeparatorChar));

                await Task.Run(() =>
                {
                    // ルートレベルからの再帰探索を開始
                    SearchRecursive(rootPath, settings, targets, projectName, true);
                });
            }
            return targets;
        }

        private void SearchRecursive(string dir, CleanupSettings settings, List<string> targets, string projectName, bool isRootLevel)
        {
            try
            {
                // --- フォルダの探索 ---
                foreach (var subDir in Directory.GetDirectories(dir))
                {
                    var dirName = Path.GetFileName(subDir);
                    bool shouldDelete = false;

                    // 1. 標準のフォルダ削除リストとの照合
                    if (settings.EnableFolderCleanup)
                    {
                        bool isMatch = settings.TargetFolders.Contains(dirName);
                        if (settings.FilterMode == FilterMode.Include && isMatch)
                        {
                            shouldDelete = true;
                        }
                        else if (settings.FilterMode == FilterMode.Exclude && !isMatch)
                        {
                            shouldDelete = true;
                        }
                    }

                    // 2. プロジェクトフォルダ名と同名かどうかの判定 (プロジェクト直下のみを対象とする)
                    if (!shouldDelete && isRootLevel && settings.EnableSameNameFolderCleanup)
                    {
                        if (string.Equals(dirName, projectName, StringComparison.OrdinalIgnoreCase))
                        {
                            shouldDelete = true;
                        }
                    }

                    if (shouldDelete)
                    {
                        targets.Add(subDir);
                        // フォルダを削除対象とした場合、その内部のスキャンは不要
                        continue;
                    }

                    // マッチしなかった場合は、さらに深く探索（直下ではないため isRootLevel は false）
                    SearchRecursive(subDir, settings, targets, projectName, false);
                }

                // --- ファイルの探索 ---
                if (settings.EnableFileCleanup)
                {
                    foreach (var file in Directory.GetFiles(dir))
                    {
                        var ext = Path.GetExtension(file);
                        bool isMatch = settings.TargetExtensions.Contains(ext);

                        if (settings.FilterMode == FilterMode.Include && isMatch)
                        {
                            targets.Add(file);
                        }
                        else if (settings.FilterMode == FilterMode.Exclude && !isMatch)
                        {
                            targets.Add(file);
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (DirectoryNotFoundException) { }
        }
    }
}