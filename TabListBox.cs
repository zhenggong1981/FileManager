using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ZiyuanFileExplorer;

/// <summary>左侧竖排标签条：自绘选中态、悬停态、关闭按钮，双击重命名。</summary>
public sealed class TabListBox : ListBox
{
    private string _activeId = "";
    private int _hoverIndex = -1;
    private bool _hoverClose;
    private int _maxItemWidth;
    private int _dropTargetIndex = -1;
    private Font _normalFont;
    private Font _activeFont;
    private Font _closeFont;

    public event EventHandler<string> CloseRequested;
    public event EventHandler<string> RenameRequested;

    /// <summary>双击标签列表的空白区域（最后一个标签下方）时触发。</summary>
    public event EventHandler BlankAreaDoubleClicked;

    public TabListBox()
    {
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = 44;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
        UpdateFonts();
    }

    /// <summary>绘制时复用字体，避免每次鼠标移动重绘都创建新 Font。</summary>
    private void UpdateFonts()
    {
        _normalFont?.Dispose();
        _activeFont?.Dispose();
        _closeFont?.Dispose();
        _normalFont = new Font(Font.FontFamily, 9f);
        _activeFont = new Font(Font.FontFamily, 9f, FontStyle.Bold);
        _closeFont = new Font(Font.FontFamily, 12f);
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateFonts();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _normalFont?.Dispose();
            _activeFont?.Dispose();
            _closeFont?.Dispose();
        }
        base.Dispose(disposing);
    }

    /// <summary>
    /// 单个标签的绘制宽度（像素）。0 表示铺满控件宽度；
    /// 大于 0 时标签背景、图标、文字与关闭按钮只占用该宽度，实现按最长名称自适应。
    /// </summary>
    [System.ComponentModel.DefaultValue(0)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int MaxItemWidth
    {
        get => _maxItemWidth;
        set
        {
            if (_maxItemWidth == value) return;
            _maxItemWidth = value;
            Invalidate();
        }
    }

    public void SetActive(string id)
    {
        if (_activeId == id) return;
        int previous = IndexOfId(_activeId);
        _activeId = id;
        InvalidateItem(previous);
        InvalidateItem(IndexOfId(id));
    }

    private int IndexOfId(string id)
    {
        for (int i = 0; i < Items.Count; i++)
            if (Items[i] is TabInfo tab && tab.Id == id) return i;
        return -1;
    }

    /// <summary>只重绘一个标签，避免鼠标移动时整栏重绘造成闪烁。</summary>
    private void InvalidateItem(int index)
    {
        if (index < 0 || index >= Items.Count) return;
        var rect = GetItemRectangle(index);
        rect.Inflate(0, 1);
        Invalidate(rect);
    }

    /// <summary>拖放悬停的标签索引；-1 表示无目标。</summary>
    [System.ComponentModel.DefaultValue(-1)]
    [System.ComponentModel.DesignerSerializationVisibility(
        System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int DropTargetIndex
    {
        get => _dropTargetIndex;
        set
        {
            if (_dropTargetIndex == value) return;
            int previous = _dropTargetIndex;
            _dropTargetIndex = value;
            InvalidateItem(previous);
            InvalidateItem(value);
        }
    }

    /// <summary>获取悬停标签；空白区域返回 null。</summary>
    internal TabInfo DropTargetTab
    {
        get
        {
            int index = _dropTargetIndex;
            return index >= 0 && index < Items.Count ? Items[index] as TabInfo : null;
        }
    }

    /// <summary>取某个标签实际占用的矩形（受 MaxItemWidth 约束）。</summary>
    private Rectangle ContentRect(int index)
    {
        Rectangle r = GetItemRectangle(index);
        int w = _maxItemWidth > 0 ? Math.Min(_maxItemWidth, r.Width) : r.Width;
        if (w < 1) w = 1;
        return new Rectangle(r.Left, r.Top, w, r.Height);
    }

    private static Rectangle CloseRect(Rectangle item) =>
        new(item.Right - 31, item.Top + (item.Height - 20) / 2, 20, 20);

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= Items.Count)
        {
            base.OnDrawItem(e);
            return;
        }

        var tab = (TabInfo)Items[e.Index];
        bool active = tab.Id == _activeId;
        bool hover = e.Index == _hoverIndex;
        bool dropTarget = e.Index == _dropTargetIndex;
        Color bg = dropTarget ? Color.FromArgb(219, 234, 254)
            : active ? Color.White : hover ? Color.FromArgb(238, 242, 248) : BackColor;

        Rectangle content = ContentRect(e.Index);

        using (var brush = new SolidBrush(bg))
            e.Graphics.FillRectangle(brush, content);

        if (active || dropTarget)
        {
            using var bar = new SolidBrush(Color.FromArgb(37, 99, 235));
            e.Graphics.FillRectangle(bar, new Rectangle(content.Left, content.Top + 9, 3, content.Height - 18));
        }

        int iconX = content.Left + 14;
        int iconY = content.Top + (content.Height - 18) / 2;
        using (Bitmap tabIcon = SystemIcons.GetLocationIcon(tab.Path, 32))
        {
            if (tabIcon != null)
                e.Graphics.DrawImage(tabIcon, new Rectangle(iconX, iconY, 18, 18));
            else
                IconPainter.DrawFolder(e.Graphics, iconX, iconY, 18);
        }

        var textRect = new Rectangle(iconX + 26, content.Top + 2,
            Math.Max(12, content.Width - 64), content.Height - 4);
        TextRenderer.DrawText(e.Graphics, tab.DisplayName, active ? _activeFont : _normalFont, textRect,
            active ? Color.FromArgb(31, 41, 55) : Color.FromArgb(71, 85, 105),
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (active || hover)
        {
            var cr = CloseRect(content);
            bool closeHot = hover && _hoverClose;
            using var closeBrush = new SolidBrush(closeHot ? Color.FromArgb(229, 233, 240) : Color.Transparent);
            e.Graphics.FillRectangle(closeBrush, cr);
            TextRenderer.DrawText(e.Graphics, "×", _closeFont, cr,
                closeHot ? Color.FromArgb(55, 65, 81) : Color.FromArgb(154, 163, 178),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int index = IndexFromPoint(e.Location);
        bool close = false;
        if (index >= 0 && index < Items.Count)
            close = CloseRect(ContentRect(index)).Contains(e.Location);

        if (index != _hoverIndex || close != _hoverClose)
        {
            int previous = _hoverIndex;
            _hoverIndex = index;
            _hoverClose = close;
            InvalidateItem(previous);
            InvalidateItem(index);
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        int previous = _hoverIndex;
        _hoverIndex = -1;
        _hoverClose = false;
        InvalidateItem(previous);
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        int index = IndexFromPoint(e.Location);
        if (index < 0 || index >= Items.Count)
        {
            // 空白区域（最后一个标签下方）双击
            if (e.Clicks == 2) BlankAreaDoubleClicked?.Invoke(this, EventArgs.Empty);
            base.OnMouseDown(e);
            return;
        }

        var tab = (TabInfo)Items[index];
        if (CloseRect(ContentRect(index)).Contains(e.Location))
        {
            CloseRequested?.Invoke(this, tab.Id);
            return;
        }

        if (e.Clicks == 2)
        {
            RenameRequested?.Invoke(this, tab.Id);
            return;
        }

        base.OnMouseDown(e);
    }
}

internal static class IconPainter
{
    public static void DrawFolder(Graphics g, int x, int y, int size)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float s = size / 24f;
        using (var back = new SolidBrush(Color.FromArgb(224, 158, 44)))
        using (var front = new SolidBrush(Color.FromArgb(240, 183, 72)))
        {
            g.FillRectangle(back, x, y + 5 * s, 24 * s, 16 * s);
            g.FillRectangle(back, x, y + 3 * s, 11 * s, 4 * s);
            g.FillRectangle(front, x + 1 * s, y + 7 * s, 22 * s, 13 * s);
        }
        g.SmoothingMode = old;
    }

    public static Bitmap CreateFolderBitmap(int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Transparent);
        DrawFolder(g, 0, 0, size);
        return bmp;
    }

    public static Bitmap CreateDocumentBitmap(int size)
    {
        var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = size / 24f;
            using var fill = new SolidBrush(Color.FromArgb(219, 229, 245));
            using var pen = new Pen(Color.FromArgb(122, 148, 185), 1.4f * s);
            g.FillRectangle(fill, 4 * s, 2 * s, 16 * s, 20 * s);
            g.DrawRectangle(pen, 4 * s, 2 * s, 16 * s, 20 * s);
            using var line = new Pen(Color.FromArgb(148, 168, 198), 1.2f * s);
            for (int i = 0; i < 4; i++)
                g.DrawLine(line, 7 * s, (8 + i * 3) * s, 17 * s, (8 + i * 3) * s);
        }
        return bmp;
    }
}
