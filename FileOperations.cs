using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace ZiyuanFileExplorer;

/// <summary>
/// 文件系统操作：复制/粘贴（含冲突重命名、递归目录、防止复制到自身子目录）和回收站删除。
/// 不依赖第三方库；Shell 删除使用 SHFileOperation + FOF_ALLOWUNDO。
/// </summary>
internal static class FileOperations
{
    public sealed class PasteResult
    {
        public int SuccessCount { get; set; }
        public List<string> Destinations { get; } = new();
        public List<string> Errors { get; } = new();
    }

    public static bool IsRootPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try
        {
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string root = Path.GetPathRoot(full)?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return !string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    public static PasteResult Paste(IEnumerable<string> sources, string targetDirectory)
    {
        var result = new PasteResult();
        if (string.IsNullOrWhiteSpace(targetDirectory) || !Directory.Exists(targetDirectory))
        {
            result.Errors.Add("目标目录不存在或不可访问。");
            return result;
        }

        foreach (string source in sources)
        {
            if (string.IsNullOrWhiteSpace(source)) continue;
            try
            {
                if (!File.Exists(source) && !Directory.Exists(source))
                    throw new FileNotFoundException("源项目不存在或不可访问。", source);
                if (IsRootPath(source))
                    throw new IOException("不能复制磁盘或共享根目录。");

                string destination = GetDestinationPath(source, targetDirectory);
                if (Directory.Exists(source))
                {
                    string sourceRoot = FullDirectory(source);
                    string targetRoot = FullDirectory(targetDirectory);
                    string destinationRoot = FullDirectory(destination);
                    bool sameDirectory = string.Equals(sourceRoot, targetRoot, StringComparison.OrdinalIgnoreCase);
                    // 同目录创建“xxx - 副本”是允许的（复制时跳过目标自身）；
                    // 但复制到源文件夹的其它子目录会无限递归，必须禁止。
                    if (!sameDirectory && destinationRoot.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("不能把文件夹复制到它自身或它的子目录中。");

                    CopyDirectory(source, destination, destination);
                }
                else
                {
                    File.Copy(source, destination, false);
                }

                result.SuccessCount++;
                result.Destinations.Add(destination);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{SafeName(source)}：{ex.Message}");
            }
        }
        return result;
    }

    /// <summary>
    /// 同目录拖放应移动而非复制：源项目的直接父目录就是目标目录。
    /// 文件夹拖到自身上也视为同目录（不生成副本）。
    /// </summary>
    public static bool IsSameDirectoryDrop(IEnumerable<string> sources, string targetDirectory)
    {
        if (string.IsNullOrWhiteSpace(targetDirectory) || !Directory.Exists(targetDirectory)) return false;
        try
        {
            string target = FullDirectory(targetDirectory);
            bool any = false;
            foreach (string source in sources)
            {
                if (string.IsNullOrWhiteSpace(source)) continue;
                any = true;
                if (Directory.Exists(source) && string.Equals(target, FullDirectory(source),
                    StringComparison.OrdinalIgnoreCase)) continue;
                string parent = Path.GetDirectoryName(source.TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (string.IsNullOrEmpty(parent) ||
                    !string.Equals(FullDirectory(parent), target, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return any;
        }
        catch { return false; }
    }

    /// <summary>
    /// 移动项目到目标目录。同目录的移动视为无操作；目标已有同名项目时报错，不覆盖。
    /// </summary>
    public static PasteResult Move(IEnumerable<string> sources, string targetDirectory)
    {
        var result = new PasteResult();
        if (string.IsNullOrWhiteSpace(targetDirectory) || !Directory.Exists(targetDirectory))
        {
            result.Errors.Add("目标目录不存在或不可访问。");
            return result;
        }

        foreach (string source in sources)
        {
            if (string.IsNullOrWhiteSpace(source)) continue;
            try
            {
                if (!File.Exists(source) && !Directory.Exists(source))
                    throw new FileNotFoundException("源项目不存在或不可访问。", source);
                if (IsRootPath(source))
                    throw new IOException("不能移动磁盘或共享根目录。");

                bool isDir = Directory.Exists(source);
                if (isDir && string.Equals(FullDirectory(targetDirectory), FullDirectory(source),
                    StringComparison.OrdinalIgnoreCase))
                {
                    // 拖到文件夹自身：无操作。
                    result.SuccessCount++;
                    result.Destinations.Add(source);
                    continue;
                }

                if (isDir && FullDirectory(targetDirectory).StartsWith(FullDirectory(source),
                    StringComparison.OrdinalIgnoreCase))
                    throw new IOException("不能把文件夹移动到它自身或它的子目录中。");

                string destination = Path.Combine(targetDirectory, SafeName(source));
                if (string.Equals(Path.GetFullPath(destination), Path.GetFullPath(source),
                    StringComparison.OrdinalIgnoreCase))
                {
                    result.SuccessCount++;
                    result.Destinations.Add(source);
                    continue;
                }
                if (File.Exists(destination) || Directory.Exists(destination))
                    throw new IOException($"目标已存在名为“{SafeName(source)}”的项目。");

                if (isDir) Directory.Move(source, destination);
                else File.Move(source, destination);

                result.SuccessCount++;
                result.Destinations.Add(destination);
            }
            catch (Exception ex)
            {
                result.Errors.Add($"{SafeName(source)}：{ex.Message}");
            }
        }
        return result;
    }

    /// <summary>判断文件拖放目标是否有效，并阻止把文件夹拖进自身或子目录。</summary>
    public static bool CanDropFilesOnDirectory(string targetDirectory, IEnumerable<string> sources)
    {
        if (string.IsNullOrWhiteSpace(targetDirectory) || !Directory.Exists(targetDirectory)) return false;
        try
        {
            bool hasSource = false;
            foreach (string source in sources)
            {
                hasSource = true;
                if (string.IsNullOrWhiteSpace(source) || IsRootPath(source)) return false;
                if (!File.Exists(source) && !Directory.Exists(source)) return false;
                if (!Directory.Exists(source)) continue;
                string sourceRoot = FullDirectory(source);
                if (string.Equals(FullDirectory(targetDirectory), sourceRoot, StringComparison.OrdinalIgnoreCase))
                    continue; // 拖到原目录允许生成“ - 副本”。
                if (FullDirectory(targetDirectory).StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return hasSource;
        }
        catch { return false; }
    }

    private static string FullDirectory(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
        + Path.DirectorySeparatorChar;

    private static string SafeName(string path)
    {
        try
        {
            string name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            return string.IsNullOrEmpty(name) ? path : name;
        }
        catch { return path; }
    }

    private static string GetDestinationPath(string source, string targetDirectory)
    {
        string name = SafeName(source);
        if (string.IsNullOrEmpty(name)) throw new IOException("无法确定源项目名称。");

        string destination = Path.Combine(targetDirectory, name);
        bool sameSource = string.Equals(Path.GetFullPath(destination), Path.GetFullPath(source),
            StringComparison.OrdinalIgnoreCase);
        // 文件夹复制到它自己所在目录时，目标会落在源内部，必须强制使用“ - 副本”名称。
        bool copyIntoSelf = Directory.Exists(source) &&
            string.Equals(FullDirectory(targetDirectory), FullDirectory(source), StringComparison.OrdinalIgnoreCase);
        if (!sameSource && !copyIntoSelf && !File.Exists(destination) && !Directory.Exists(destination))
            return destination;

        bool isDir = Directory.Exists(source);
        string stem = isDir ? name : Path.GetFileNameWithoutExtension(name);
        string ext = isDir ? "" : Path.GetExtension(name);
        for (int i = 1; ; i++)
        {
            string suffix = i == 1 ? " - 副本" : $" - 副本 ({i})";
            string candidate = Path.Combine(targetDirectory, stem + suffix + ext);
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
        }
    }

    private static void CopyDirectory(string sourceDirectory, string destinationDirectory, string skipDirectory = null)
    {
        Directory.CreateDirectory(destinationDirectory);
        foreach (string file in Directory.GetFiles(sourceDirectory))
            File.Copy(file, Path.Combine(destinationDirectory, Path.GetFileName(file)), false);

        foreach (string directory in Directory.GetDirectories(sourceDirectory))
        {
            // 同目录粘贴时，目标文件夹刚刚创建，不能把它自身再复制进去。
            if (skipDirectory != null &&
                string.Equals(Path.GetFullPath(directory), Path.GetFullPath(skipDirectory), StringComparison.OrdinalIgnoreCase))
                continue;
            // 跳过 junction/符号链接目录，避免递归进入链接目标造成无限循环。
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) continue;

            CopyDirectory(directory, Path.Combine(destinationDirectory, Path.GetFileName(directory)));
        }
        Directory.SetLastWriteTimeUtc(destinationDirectory, Directory.GetLastWriteTimeUtc(sourceDirectory));
    }

    /// <summary>
    /// 重命名文件或文件夹。newName 只能是名称，不能包含路径；不覆盖已有项目。
    /// 返回新路径，名称未改变时返回原路径。
    /// </summary>
    public static string Rename(string sourcePath, string newName)
    {
        if (string.IsNullOrWhiteSpace(sourcePath)) throw new IOException("源项目不存在。");
        if (IsRootPath(sourcePath)) throw new IOException("不能重命名磁盘或共享根目录。");

        bool isDirectory = Directory.Exists(sourcePath);
        if (!isDirectory && !File.Exists(sourcePath))
            throw new FileNotFoundException("源项目不存在或不可访问。", sourcePath);

        string name = (newName ?? "").Trim();
        if (name.Length == 0) throw new ArgumentException("名称不能为空。");
        if (name is "." or "..") throw new ArgumentException("名称不能是“.”或“..”。");
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.IndexOfAny(new[] { '\\', '/', ':' }) >= 0)
            throw new ArgumentException("名称不能包含路径分隔符或非法字符。");

        string directory = Path.GetDirectoryName(sourcePath.TrimEnd(Path.DirectorySeparatorChar));
        if (string.IsNullOrEmpty(directory)) throw new IOException("无法确定源项目所在目录。");
        string destination = Path.Combine(directory, name);
        if (File.Exists(destination) || Directory.Exists(destination))
        {
            if (string.Equals(Path.GetFullPath(sourcePath), Path.GetFullPath(destination),
                StringComparison.OrdinalIgnoreCase))
                return sourcePath; // Windows 下仅大小写不同也视为未改变，避免自行处理大小写敏感重命名。
            throw new IOException($"已存在名为“{name}”的项目，请换一个名称。");
        }

        if (isDirectory) Directory.Move(sourcePath, destination);
        else File.Move(sourcePath, destination);
        return destination;
    }

    private const uint FO_DELETE = 0x0003;
    private const uint FOF_SILENT = 0x0004;
    private const uint FOF_NOCONFIRMATION = 0x0010;
    private const uint FOF_ALLOWUNDO = 0x0040;
    private const uint FOF_NOERRORUI = 0x0400;

    // SHFILEOPSTRUCT 的 fFlags 是 32 位 FILEOP_FLAGS，不能声明成 ushort；
    // 否则后续 BOOL/指针字段偏移错位，Shell 回写时会造成本机访问冲突。
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string pTo;
        public uint fFlags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

    /// <summary>把文件或文件夹移入回收站；返回 0 表示成功，否则为 Windows 错误码。</summary>
    public static int SendToRecycleBin(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || IsRootPath(path)) return 2;
        var operation = new SHFILEOPSTRUCT
        {
            hwnd = IntPtr.Zero,
            wFunc = FO_DELETE,
            // Marshal 会再补一个终止符，因此这里以单个 \0 结尾即可形成双 null。
            pFrom = path + "\0",
            pTo = null,
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_SILENT,
            fAnyOperationsAborted = false,
            hNameMappings = IntPtr.Zero,
            lpszProgressTitle = null
        };
        return SHFileOperation(ref operation);
    }
}
