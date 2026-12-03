using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Win32;

namespace ZiyuanFileExplorer;

/// <summary>
/// 文件名快速搜索：支持通配符（* 与 ?）的递归遍历与匹配。
/// 目标是在当前目录下快速定位文件，行为参照 Everything 的“按文件名匹配”。
/// </summary>
internal static class FileSearch
{
    /// <summary>遍历结果：一条路径及其是否为目录。</summary>
    internal readonly struct Hit
    {
        public Hit(string path, bool isDir) { Path = path; IsDir = isDir; }
        public string Path { get; }
        public bool IsDir { get; }
    }

    /// <summary>
    /// 读取资源管理器的隐藏项目模式：0=不显示，1=显示隐藏项目，2=显示受保护的隐藏项目。
    /// 与 HKCU\...\Explorer\Advanced\Hidden 的取值一致。
    /// </summary>
    public static int ShowHiddenMode
    {
        get
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", false);
                object value = key?.GetValue("Hidden");
                return value is int mode && mode >= 0 && mode <= 2 ? mode : 0;
            }
            catch
            {
                return 0;
            }
        }
    }

    /// <summary>判断文件属性是否应按照当前资源管理器设置显示。</summary>
    public static bool IsVisible(FileAttributes attrs, int showHiddenMode)
    {
        if (showHiddenMode >= 2) return true;
        if ((attrs & FileAttributes.Hidden) != 0) return showHiddenMode >= 1;
        // System 属性项目只有开启「显示受保护的隐藏项目」时才可见。
        if ((attrs & FileAttributes.System) != 0) return false;
        return true;
    }

    /// <summary>关键字里是否含有通配符。</summary>
    public static bool HasWildcard(string keyword)
        => !string.IsNullOrEmpty(keyword) && (keyword.IndexOf('*') >= 0 || keyword.IndexOf('?') >= 0);

    /// <summary>
    /// 判断文件名是否匹配关键字。
    /// 含通配符时按通配符规则整体匹配（* 任意长度，? 单个字符），否则按“包含”匹配，
    /// 与 Everything 的习惯一致；两种方式都忽略大小写。
    /// </summary>
    public static bool IsMatch(string fileName, string keyword)
    {
        if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(keyword)) return false;
        return HasWildcard(keyword)
            ? WildcardMatch(fileName, keyword)
            : fileName.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>经典通配符匹配：* 匹配任意长度，? 匹配单个字符，忽略大小写。</summary>
    private static bool WildcardMatch(string text, string pattern)
    {
        int t = 0, p = 0;
        int starIndex = -1, matchIndex = 0;

        while (t < text.Length)
        {
            if (p < pattern.Length && (pattern[p] == '?' ||
                char.ToUpperInvariant(pattern[p]) == char.ToUpperInvariant(text[t])))
            {
                p++;
                t++;
            }
            else if (p < pattern.Length && pattern[p] == '*')
            {
                starIndex = p;
                matchIndex = t;
                p++;
            }
            else if (starIndex >= 0)
            {
                // 回溯：让上一个 * 多吞掉一个字符
                p = starIndex + 1;
                t = ++matchIndex;
            }
            else
            {
                return false;
            }
        }
        while (p < pattern.Length && pattern[p] == '*') p++;
        return p == pattern.Length;
    }

    /// <summary>
    /// 递归遍历目录，产出其中的文件与子目录（不跟随联接/符号链接，避免环路）。
    /// 遇到无权限或已消失的目录直接跳过，不影响其它目录的遍历。
    /// </summary>
    public static IEnumerable<Hit> Enumerate(string root, bool recursive, CancellationToken token)
    {
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) yield break;

        var pending = new Stack<string>();
        pending.Push(root);
        int showHiddenMode = ShowHiddenMode;

        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            string dir = pending.Pop();

            string[] entries;
            try
            {
                entries = Directory.GetFileSystemEntries(dir);
            }
            catch (UnauthorizedAccessException) { continue; }
            catch (DirectoryNotFoundException) { continue; }
            catch (IOException) { continue; }
            catch (System.Security.SecurityException) { continue; }

            foreach (string path in entries)
            {
                token.ThrowIfCancellationRequested();

                FileAttributes attrs;
                try { attrs = File.GetAttributes(path); }
                catch (FileNotFoundException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                catch (UnauthorizedAccessException) { continue; }
                catch (IOException) { continue; }

                // 与资源管理器一致：隐藏目录既不显示，也不进入递归搜索。
                if (!IsVisible(attrs, showHiddenMode)) continue;

                bool isDir = (attrs & FileAttributes.Directory) != 0;
                yield return new Hit(path, isDir);

                if (isDir && recursive && (attrs & FileAttributes.ReparsePoint) == 0)
                    pending.Push(path);
            }
        }
    }

    /// <summary>取出可用于搜索的本地固定磁盘（跳过光驱、网络盘与未就绪的盘）。</summary>
    public static List<string> GetSearchableDrives()
    {
        var list = new List<string>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (drive.DriveType != DriveType.Fixed) continue;
                if (!drive.IsReady) continue;
                list.Add(drive.RootDirectory.FullName);
            }
        }
        catch { /* 枚举失败时返回已收集到的部分 */ }
        return list;
    }
}
