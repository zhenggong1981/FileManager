using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;

namespace ZiyuanFileExplorer;

/// <summary>
/// 系统「此电脑」图标加载器。
///
/// 说明：「此电脑」是 Shell 命名空间中的虚拟节点，常规接口
/// （SHGetFileInfo / SHGetStockIconInfo / SHGetKnownFolderIcon / IShellItemImageFactory 等）
/// 在较新的 Windows 11 上都无法返回它的图标（分别返回 0 / E_INVALIDARG / 导出缺失 / 崩溃）。
/// 因此改为从系统 DLL 的图标资源中抽取，并用内置参考图做一次一致性校验：
/// 校验通过说明该资源确实是「此电脑」图标，直接采用系统图标；
/// 校验不通过（其它 Windows 版本资源序号不同）则回退到内置参考图，
/// 保证既不会显示成别的图标，也不会出现空白。
/// </summary>
internal static class SystemIcons
{
    /// <summary>ddores.dll 中「此电脑」图标的资源索引（Windows 11 实测）。</summary>
    private const int ThisPcIconIndex = 14;

    /// <summary>与内置参考图的平均像素差阈值（0-255，越小越严格）。</summary>
    private const double SimilarThreshold = 24;

    private static readonly object Sync = new object();
    private static Bitmap _thisPc16;
    private static Bitmap _thisPc32;
    private static readonly Dictionary<string, Bitmap> PathIconCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    // 文件内容缩略图缓存：key = 尺寸|路径|最后修改时间；null 表示确认无缩略图，避免重复调用 Shell。
    private static readonly Dictionary<string, Bitmap> ThumbnailCache = new(StringComparer.OrdinalIgnoreCase);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_SMALLICON = 0x000000001;

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes,
        ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    /// <summary>获取标签/位置对应的系统图标，兼容「此电脑」虚拟节点。</summary>
    public static Bitmap GetLocationIcon(string path, int size = 16)
    {
        if (string.Equals(path, "::{ThisPC}", StringComparison.OrdinalIgnoreCase))
            return GetThisPcIcon(size);
        return GetPathIcon(path, size);
    }

    private static readonly HashSet<string> ThumbnailExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff", ".ico", ".webp"
    };

    // 纯文本/二进制类文件基本不会有内容缩略图，跳过 Shell 调用，避免大目录或搜索结果逐个查询拖慢界面。
    private static readonly HashSet<string> NoThumbnailExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".log", ".ini", ".cfg", ".conf", ".cs", ".vb", ".cpp", ".h", ".hpp",
        ".js", ".ts", ".json", ".xml", ".yml", ".yaml", ".md", ".csv", ".sql",
        ".exe", ".dll", ".sys", ".pdb", ".obj", ".lib", ".bin", ".dat",
        ".zip", ".rar", ".7z", ".gz", ".tar", ".cab", ".msi", ".tmp"
    };

    private const int SIIGBF_BIGGERSIZEOK = 0x00000001;
    private const int SIIGBF_THUMBNAILONLY = 0x00000008;
    private const int MaxThumbnailCache = 512;

    [StructLayout(LayoutKind.Sequential)]
    private struct SIZE { public int cx; public int cy; }

    // 只声明 GetImage 一个方法：该接口直接继承 IUnknown，多声明方法会导致 vtable 槽位错位。
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr phbm);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHCreateItemFromParsingName(string pszPath, IntPtr pbc, ref Guid riid,
        [MarshalAs(UnmanagedType.Interface)] out object ppv);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    /// <summary>
    /// 生成文件内容缩略图：常见图片直接解码，其余格式向 Windows Shell 请求与资源管理器一致的内容缩略图；
    /// 3mf 在 Shell 没有缩略图提供程序时，再读取 OPC 包内嵌的预览图。失败返回 null。
    /// 返回的位图由调用方释放；缓存中保存独立副本。
    /// </summary>
    public static Bitmap CreateThumbnail(string path, int size)
    {
        if (string.IsNullOrEmpty(path) || (!File.Exists(path) && !Directory.Exists(path))) return null;

        string key = $"{size}|{path}|{File.GetLastWriteTimeUtc(path).Ticks}";
        lock (Sync)
        {
            if (ThumbnailCache.TryGetValue(key, out Bitmap cached))
                return cached == null ? null : new Bitmap(cached);
        }

        Bitmap result = null;
        try
        {
            string ext = Path.GetExtension(path);
            bool image = !string.IsNullOrEmpty(ext) && ThumbnailExtensions.Contains(ext);
            bool skipShell = !string.IsNullOrEmpty(ext) && NoThumbnailExtensions.Contains(ext);

            if (image)
            {
                // 图片优先用 GDI+ 解码（更快、可处理 EXIF）；webp 等 GDI+ 不支持时回退到 Shell。
                result = CreateImageThumbnail(path, size) ?? GetShellThumbnail(path, size);
            }
            else if (!skipShell)
            {
                result = GetShellThumbnail(path, size);
                // 系统未安装 3mf 缩略图提供程序时，直接读包内预览图。
                if (result == null && string.Equals(ext, ".3mf", StringComparison.OrdinalIgnoreCase))
                    result = ReadEmbeddedThumbnail(path, size);
            }
        }
        catch
        {
            result?.Dispose();
            result = null;
        }

        lock (Sync)
        {
            if (ThumbnailCache.Count >= MaxThumbnailCache) ThumbnailCache.Clear();
            ThumbnailCache[key] = result == null ? null : new Bitmap(result);
        }
        return result;
    }

    /// <summary>向 Windows Shell 请求真实内容缩略图（THUMBNAILONLY，不含图标回退），要求 STA 线程。</summary>
    private static Bitmap GetShellThumbnail(string path, int size)
    {
        // 缩略图提供程序多数要求 STA；后台线程直接放弃，避免 COM 异常。
        if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA) return null;

        IntPtr hbmp = IntPtr.Zero;
        object shellItem = null;
        try
        {
            var iid = new Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b");
            int hr = SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out shellItem);
            if (hr != 0 || shellItem is not IShellItemImageFactory factory) return null;

            // BIGGERSIZEOK 允许返回更大的原图，再由 FitBitmap 等比缩放；
            // THUMBNAILONLY 确保只取内容缩略图，拿不到就失败，由调用方回退到系统图标。
            hr = factory.GetImage(new SIZE { cx = size, cy = size },
                SIIGBF_BIGGERSIZEOK | SIIGBF_THUMBNAILONLY, out hbmp);
            if (hr != 0 || hbmp == IntPtr.Zero) return null;

            using (var native = Bitmap.FromHbitmap(hbmp))
            using (var copy = new Bitmap(native))
                return FitBitmap(copy, size);
        }
        catch
        {
            return null;
        }
        finally
        {
            if (hbmp != IntPtr.Zero) DeleteObject(hbmp);
            if (shellItem != null) Marshal.ReleaseComObject(shellItem);
        }
    }

    /// <summary>读取 3mf（OPC/ZIP）包内嵌的预览图，例如 Metadata/thumbnail.png。</summary>
    private static Bitmap ReadEmbeddedThumbnail(string path, int size)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            foreach (var entry in zip.Entries)
            {
                string name = entry.FullName.Replace('\\', '/');
                if (name.IndexOf("thumbnail", StringComparison.OrdinalIgnoreCase) < 0
                    && !name.StartsWith("Metadata/", StringComparison.OrdinalIgnoreCase)) continue;
                string ext = Path.GetExtension(name);
                if (!ext.Equals(".png", StringComparison.OrdinalIgnoreCase)
                    && !ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase)
                    && !ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)
                    && !ext.Equals(".bmp", StringComparison.OrdinalIgnoreCase)) continue;

                using var buffer = new MemoryStream();
                using (var stream = entry.Open()) stream.CopyTo(buffer);
                if (buffer.Length == 0) continue;
                buffer.Position = 0;
                using var image = Image.FromStream(buffer);
                return FitBitmap(image, size);
            }
        }
        catch { /* 不是有效 OPC 包或没有内嵌预览图 */ }
        return null;
    }

    /// <summary>把图像等比居中绘制到 size×size 的透明画布。</summary>
    private static Bitmap FitBitmap(Image source, int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        double scale = Math.Min((double)size / source.Width, (double)size / source.Height);
        int w = Math.Max(1, (int)(source.Width * scale));
        int h = Math.Max(1, (int)(source.Height * scale));
        g.DrawImage(source, new Rectangle((size - w) / 2, (size - h) / 2, w, h));
        return bmp;
    }

    /// <summary>为常见图片文件生成保持比例的缩略图；不支持或失败时返回 null。</summary>
    public static Bitmap CreateImageThumbnail(string path, int size)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        string ext = Path.GetExtension(path);
        if (string.IsNullOrEmpty(ext) || !ThumbnailExtensions.Contains(ext)) return null;

        Image source = null;
        try
        {
            source = Image.FromFile(path);
            ApplyExifRotation(source);
            return FitBitmap(source, size);
        }
        catch
        {
            return null;
        }
        finally
        {
            source?.Dispose();
        }
    }

    /// <summary>把系统图标居中放入更大的缩略图画布，避免拉伸变形。</summary>
    public static Bitmap CreateCenteredIcon(Bitmap source, int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        int w = Math.Min(source.Width, size);
        int h = Math.Min(source.Height, size);
        g.DrawImage(source, new Rectangle((size - w) / 2, (size - h) / 2, w, h));
        return bmp;
    }

    private static void ApplyExifRotation(Image image)
    {
        const int OrientationId = 0x0112;
        if (Array.IndexOf(image.PropertyIdList, OrientationId) < 0) return;
        int orientation = BitConverter.ToInt16(image.GetPropertyItem(OrientationId).Value, 0);
        switch (orientation)
        {
            case 2: image.RotateFlip(RotateFlipType.RotateNoneFlipX); break;
            case 3: image.RotateFlip(RotateFlipType.Rotate180FlipNone); break;
            case 4: image.RotateFlip(RotateFlipType.Rotate180FlipX); break;
            case 5: image.RotateFlip(RotateFlipType.Rotate90FlipX); break;
            case 6: image.RotateFlip(RotateFlipType.Rotate90FlipNone); break;
            case 7: image.RotateFlip(RotateFlipType.Rotate270FlipX); break;
            case 8: image.RotateFlip(RotateFlipType.Rotate270FlipNone); break;
        }
    }

    /// <summary>获取真实文件/文件夹路径对应的系统小图标；失败时返回 null。</summary>
    public static Bitmap GetPathIcon(string path, int size = 16)
    {
        if (string.IsNullOrEmpty(path)) return null;
        int iconSize = size <= 16 ? 16 : 32;
        string key = iconSize + "|" + path;
        lock (Sync)
        {
            if (PathIconCache.TryGetValue(key, out Bitmap cached)) return new Bitmap(cached);
        }

        Bitmap result = null;
        SHFILEINFO info = new SHFILEINFO();
        IntPtr handle = SHGetFileInfo(path, 0, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(),
            SHGFI_ICON | SHGFI_SMALLICON);
        try
        {
            if (handle != IntPtr.Zero && info.hIcon != IntPtr.Zero)
            {
                using Icon icon = Icon.FromHandle(info.hIcon);
                result = new Bitmap(iconSize, iconSize, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(result))
                {
                    g.Clear(Color.Transparent);
                    g.DrawIcon(icon, new Rectangle(0, 0, iconSize, iconSize));
                }
            }
        }
        catch
        {
            result?.Dispose();
            result = null;
        }
        finally
        {
            if (info.hIcon != IntPtr.Zero) DestroyIcon(info.hIcon);
        }

        if (result != null)
        {
            lock (Sync) PathIconCache[key] = new Bitmap(result);
        }
        return result;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string lpszFile, int nIconIndex, IntPtr[] phiconLarge, IntPtr[] phiconSmall, uint nIcons);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    /// <summary>
    /// 获取系统「此电脑」图标（16 或 32 像素），每次返回独立副本。
    /// </summary>
    public static Bitmap GetThisPcIcon(int size = 16)
    {
        bool small = size <= 16;
        lock (Sync)
        {
            Bitmap cached = small ? _thisPc16 : _thisPc32;
            if (cached == null)
            {
                cached = Resolve(small ? 16 : 32);
                if (small) _thisPc16 = cached; else _thisPc32 = cached;
            }
            return new Bitmap(cached);
        }
    }

    private static Bitmap Resolve(int size)
    {
        Bitmap reference = LoadReference(size);
        Bitmap fromSystem = ExtractFromSystem(size);
        if (fromSystem != null && (reference == null || IsSimilar(fromSystem, reference)))
        {
            reference?.Dispose();
            return fromSystem;
        }
        fromSystem?.Dispose();
        return reference ?? DrawFallback(size);
    }

    /// <summary>读取内置参考图（从本机系统抽取的「此电脑」图标）。</summary>
    private static Bitmap LoadReference(int size)
    {
        try
        {
            Bitmap bmp = size <= 16 ? Properties.Resources.icon_thispc_16 : Properties.Resources.icon_thispc_32;
            return bmp == null ? null : new Bitmap(bmp);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>从系统 DLL 的图标资源中抽取「此电脑」图标。</summary>
    private static Bitmap ExtractFromSystem(int size)
    {
        string sys = Environment.GetFolderPath(Environment.SpecialFolder.System);
        if (string.IsNullOrEmpty(sys)) return null;

        foreach (string dll in new[] { Path.Combine(sys, "ddores.dll"), Path.Combine(sys, "imageres.dll") })
        {
            if (!File.Exists(dll)) continue;

            var large = new IntPtr[1];
            var small = new IntPtr[1];
            try
            {
                if (ExtractIconEx(dll, ThisPcIconIndex, large, small, 1) == 0) continue;

                IntPtr handle = size <= 16 ? small[0] : large[0];
                if (handle == IntPtr.Zero) handle = size <= 16 ? large[0] : small[0];
                if (handle == IntPtr.Zero) continue;

                Icon ico = Icon.FromHandle(handle);
                var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.DrawIcon(ico, new Rectangle(0, 0, size, size));
                }
                return bmp;
            }
            catch
            {
                // 该 DLL 中没有可用图标，换下一个候选
            }
            finally
            {
                if (large[0] != IntPtr.Zero) DestroyIcon(large[0]);
                if (small[0] != IntPtr.Zero) DestroyIcon(small[0]);
            }
        }
        return null;
    }

    /// <summary>逐像素比较候选图标与参考图，平均差小于阈值即认为是同一图标。</summary>
    private static bool IsSimilar(Bitmap candidate, Bitmap reference)
    {
        if (candidate == null || reference == null) return false;
        if (candidate.Width != reference.Width || candidate.Height != reference.Height) return false;

        double sum = 0;
        int count = 0;
        for (int y = 0; y < reference.Height; y++)
        {
            for (int x = 0; x < reference.Width; x++)
            {
                Color c = candidate.GetPixel(x, y);
                Color r = reference.GetPixel(x, y);
                if (c.A < 16 || r.A < 16) continue;
                sum += Math.Abs(c.R - r.R) + Math.Abs(c.G - r.G) + Math.Abs(c.B - r.B);
                count++;
            }
        }
        if (count == 0) return false;
        return sum / count <= SimilarThreshold;
    }

    /// <summary>最后兜底：自绘一个与系统一致的青蓝色显示器造型。</summary>
    private static Bitmap DrawFallback(int size)
    {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int pad = Math.Max(1, size / 8);
        int w = size - pad * 2;
        int screenH = Math.Max(2, (int)(w * 0.62));
        using (var frame = new SolidBrush(Color.FromArgb(214, 219, 228)))
            g.FillRectangle(frame, pad, pad, w, screenH);
        using (var screen = new SolidBrush(Color.FromArgb(28, 158, 196)))
            g.FillRectangle(screen, pad + 1, pad + 1, w - 2, screenH - 2);

        int baseH = Math.Max(1, size / 8);
        using (var stand = new SolidBrush(Color.FromArgb(196, 202, 212)))
            g.FillRectangle(stand, pad + w / 8, pad + screenH, w - w / 4, baseH);
        return bmp;
    }
}
