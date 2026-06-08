using System;
using System.IO;
using System.Runtime.InteropServices;

namespace VSCleaner.Models
{
    public class SafeDeleter
    {
        // --- Windows Native API 定義 ---

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd;
            public uint wFunc;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pFrom;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string pTo;
            public ushort fFlags;
            public bool fAnyOperationsAborted;
            public IntPtr hNameMappings;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string lpszProgressTitle;
        }

        private const uint FO_DELETE = 0x0003;
        private const ushort FOF_ALLOWUNDO = 0x0040;      // ゴミ箱へ送る
        private const ushort FOF_NOCONFIRMATION = 0x0010; // 確認ダイアログを表示しない
        private const ushort FOF_SILENT = 0x0004;         // 進捗ダイアログを表示しない
        private const ushort FOF_NOERRORUI = 0x0400;      // エラーUIを表示しない

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperation([In] ref SHFILEOPSTRUCT lpFileOp);

        // --- 公開メソッド ---

        /// <summary>
        /// ファイルを削除します。設定に応じてゴミ箱への移動か完全削除を選択します。
        /// </summary>
        public static bool TryDeleteFile(string filePath, bool useRecycleBin, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (IsProtectedPath(filePath))
            {
                errorMessage = "システム保護: ルート直下の操作は制限されています。";
                return false;
            }

            if (useRecycleBin)
            {
                return SendToRecycleBin(filePath, out errorMessage);
            }
            else
            {
                return DeleteFilePermanently(filePath, out errorMessage);
            }
        }

        /// <summary>
        /// フォルダを削除します。設定に応じてゴミ箱への移動か完全削除を選択します。
        /// </summary>
        public static bool TryDeleteDirectoryBulk(string dirPath, bool useRecycleBin, out string errorMessage)
        {
            errorMessage = string.Empty;
            if (IsProtectedPath(dirPath))
            {
                errorMessage = "システム保護: ルート直下の操作は制限されています。";
                return false;
            }

            if (useRecycleBin)
            {
                return SendToRecycleBin(dirPath, out errorMessage);
            }
            else
            {
                return DeleteDirectoryPermanently(dirPath, out errorMessage);
            }
        }

        // --- 内部ロジック ---

        private static bool SendToRecycleBin(string path, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                // SHFileOperation の pFrom はダブル null 終端が必要
                var fileOp = new SHFILEOPSTRUCT
                {
                    wFunc = FO_DELETE,
                    pFrom = path + "\0\0",
                    fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI
                };

                int result = SHFileOperation(ref fileOp);
                if (result != 0)
                {
                    errorMessage = $"Win32 Error: {result} (ファイルがロックされている可能性があります)";
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private static bool DeleteFilePermanently(string filePath, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                var attr = File.GetAttributes(filePath);
                if ((attr & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                {
                    File.SetAttributes(filePath, attr & ~FileAttributes.ReadOnly);
                }
                File.Delete(filePath);
                return true;
            }
            catch (IOException) { errorMessage = "ファイルが使用中です。"; return false; }
            catch (Exception ex) { errorMessage = ex.Message; return false; }
        }

        private static bool DeleteDirectoryPermanently(string dirPath, out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                Directory.Delete(dirPath, true);
                return true;
            }
            catch (IOException) { errorMessage = "フォルダ内のファイルが使用中です。"; return false; }
            catch (Exception ex) { errorMessage = ex.Message; return false; }
        }

        private static bool IsProtectedPath(string path)
        {
            try
            {
                var fullPath = Path.GetFullPath(path);
                var root = Path.GetPathRoot(fullPath);
                return string.Equals(fullPath, root, StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(Path.GetDirectoryName(fullPath), root, StringComparison.OrdinalIgnoreCase);
            }
            catch { return true; }
        }
    }
}