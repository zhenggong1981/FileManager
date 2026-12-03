using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ZiyuanFileExplorer;

internal sealed class TabInfo
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新标签";
    public string Path { get; set; } = "";
    public List<string> History { get; set; } = new();
    public int Index { get; set; }
    public bool CustomName { get; set; }

    [JsonIgnore]
    public string DisplayName => CustomName ? Name : SafeBase(Name);

    private static string SafeBase(string path)
    {
        if (string.IsNullOrEmpty(path)) return "新标签";
        string s = path.Replace('/', '\\').TrimEnd('\\');
        int i = s.LastIndexOf('\\');
        string name = i >= 0 ? s[(i + 1)..] : s;
        return string.IsNullOrEmpty(name) ? (string.IsNullOrEmpty(s) ? "新标签" : s) : name;
    }
}

internal sealed class FavoriteItem
{
    public string Path { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsDir { get; set; }
    public string Extension { get; set; } = "";
    public long AddedAt { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}

internal sealed class FileEntry
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public bool IsDir { get; set; }
    public string Extension { get; set; } = "";
    public long Size { get; set; }
    public DateTime Modified { get; set; }

    /// <summary>搜索结果里相对于搜索根目录的位置（所在子目录）。</summary>
    public string Location { get; set; } = "";
}

internal sealed class AppState
{
    public List<TabInfo> Tabs { get; set; } = new();
    public string ActiveTabId { get; set; } = "";
    public List<FavoriteItem> Favorites { get; set; } = new();
    public bool GridView { get; set; }

    /// <summary>是否处于缩略图视图（网格视图的一种，图片显示内容预览）。</summary>
    public bool ThumbnailView { get; set; }

    public int SidebarWidth { get; set; } = 224;

    /// <summary>双击收藏夹里的文件夹时，是否在新标签页打开。</summary>
    public bool OpenFavoriteInNewTab { get; set; }

    /// <summary>是否允许「双击标签页空白处」触发标签宽度自适应。</summary>
    public bool TabWidthAutoFitEnabled { get; set; } = true;

    /// <summary>当前打开的文件夹标签是否总是显示在标签栏最上方（第一位）。</summary>
    public bool ActiveTabOnTop { get; set; }

    /// <summary>标签页当前是否处于自适应宽度模式。</summary>
    public bool TabWidthAutoFit { get; set; }
}
