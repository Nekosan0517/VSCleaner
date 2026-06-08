using System;
using System.Collections.Generic;

namespace VSCleaner.Models
{
    public enum FilterMode { Include, Exclude }

    public class CleanupSettings
    {
        // --- 対象トグル (複数選択可) ---
        public bool EnableFolderCleanup { get; set; } = true;

        // 追加: プロジェクトフォルダと同名のサブフォルダを削除するか
        public bool EnableSameNameFolderCleanup { get; set; } = false;

        public bool EnableFileCleanup { get; set; } = false;

        // --- 削除方式トグル ---
        public bool UseRecycleBin { get; set; } = true;

        // --- フィルタリング設定 ---
        public FilterMode FilterMode { get; set; } = FilterMode.Include;

        // --- 対象リスト ---
        public HashSet<string> TargetExtensions { get; set; } = new(StringComparer.OrdinalIgnoreCase);

        public HashSet<string> TargetFolders { get; set; } = new(StringComparer.OrdinalIgnoreCase)
        {
            ".vs", "x64", "bin", "obj", "TestResults", "Debug", "Release"
        };
    }
}