using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ZiyuanFileExplorer;

public partial class MainForm : Form
{
    private readonly List<TabInfo> _tabs = new();
    private readonly List<FavoriteItem> _favorites = new();
    private readonly ImageList _smallIcons = new() { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
    private readonly ImageList _largeIcons = new() { ImageSize = new Size(32, 32), ColorDepth = ColorDepth.Depth32Bit };
    private readonly ImageList _thumbnailIcons = new() { ImageSize = new Size(64, 64), ColorDepth = ColorDepth.Depth32Bit };
    private readonly Dictionary<string, int> _iconCache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 状态文件路径（应用改名后的新目录）。
    /// </summary>
    private readonly string _stateFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZiyuanFileExplorer", "state.json");

    /// <summary>
    /// 改名前使用的旧状态文件路径。
    /// 仅用于一次性迁移：首次启动时若新文件不存在而旧文件存在，
    /// 则读取旧内容并写回新位置，避免丢失已保存的标签页与收藏。
    /// </summary>
    private readonly string _legacyStateFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ZiliaoManager", "state.json");

    private TabInfo _activeTab;
    private List<FileEntry> _entries = new();
    private bool _favoritesView;
    private bool _gridView;
    private bool _thumbnailView;
    private bool _suppressTabEvent;
    private int _desiredSidebarWidth = 224;
    private ContextMenuStrip _contextMenu;
    private ToolStripMenuItem _copyMenuItem;
    private ToolStripMenuItem _pasteMenuItem;
    private ToolStripMenuItem _deleteMenuItem;
    private ToolStripMenuItem _renameMenuItem;
    private ToolStripMenuItem _openInNewTabMenuItem;
    private ToolStripMenuItem _openInExplorerMenuItem;

    /// <summary>
    /// 是否运行在 Visual Studio 设计器中。
    ///
    /// 设计器会实例化窗体并把它挂到设计表面上，这一过程会走到
    /// Form.OnVisibleChanged -> 布局 -> 首次绘制。此时若构造函数里有
    /// GDI+ 位图操作（图标加载）或磁盘枚举，一旦设计器宿主环境出现异常
    /// （例如设计器缓存损坏、宿主进程框架版本不匹配），就会抛
    /// "A generic error occurred in GDI+" 并让设计器报
    /// 「控件在设计器中引发了一个未经处理的异常」。
    ///
    /// 因此设计时一律跳过这些运行时逻辑 —— 它们对设计布局毫无作用。
    /// </summary>
    private static bool IsDesignTime =>
        System.ComponentModel.LicenseManager.UsageMode == System.ComponentModel.LicenseUsageMode.Designtime;

    // 文件搜索
    private CancellationTokenSource _searchCts;
    private System.Windows.Forms.Timer _searchDebounce;
    private readonly List<FileEntry> _searchEntries = new();
    private bool _searchMode;              // 文件列表当前显示的是搜索结果
    private bool _suppressSearchEvent;     // 程序内部改写搜索框时不触发搜索
    private int _searchGeneration;         // 搜索批次号，避免旧结果回填到新一轮搜索
    private string _pendingSelectPath;     // 打开搜索结果后需要选中的文件

    // 设置项
    private bool _openFavoriteInNewTab;      // 双击收藏夹文件夹是否在新标签页打开
    private bool _tabWidthAutoFitEnabled = true; // 是否允许双击标签页空白处自适应宽度
    private bool _tabAutoFit;                // 标签当前是否处于自适应宽度模式
    private bool _activeTabOnTop;            // 当前打开的文件夹标签是否总是显示在标签栏最上方
    private int _lastHiddenMode = -1;        // 上次加载目录时的系统隐藏项目设置
    private string _sortColumnName = "";     // 当前排序列（按列名识别，适配不同视图）
    private bool _sortAscending = true;     // 当前排序方向

    private const string ThisPcPath = "::{ThisPC}";
    private static bool IsThisPc(string path) => string.Equals(path, ThisPcPath, StringComparison.OrdinalIgnoreCase);

    /// <summary>逗号键（Keys 枚举里没有对应成员，用虚拟键码表示），用于 Ctrl+, 打开设置。</summary>
    private const Keys CommaKey = (Keys)0xBC;

    private static readonly Color Accent = Color.FromArgb(37, 99, 235);
    private static readonly Color AccentSoft = Color.FromArgb(232, 240, 255);
    private static readonly Color Muted = Color.FromArgb(107, 114, 128);
    private static readonly ToolTip NavToolTip = new();

    private static string LocationName(string path)
    {
        if (IsThisPc(path)) return "此电脑";
        if (string.IsNullOrEmpty(path)) return "新标签";
        string s = path.TrimEnd('\\');
        if (s.Length == 2 && s[1] == ':') return s;
        string name = Path.GetFileName(s);
        return string.IsNullOrEmpty(name) ? (string.IsNullOrEmpty(s) ? "新标签" : s) : name;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, ref NativeRect lParam);

    private const uint EM_SETRECT = 0x00B3;

    private const uint LVM_SCROLL = 0x1014;

    private void ResetListScroll()
    {
        try
        {
            if (_files.IsDisposed || !_files.IsHandleCreated) return;
            if (_gridView)
            {
                _files.View = View.Details;
                _files.View = View.LargeIcon;
            }
            SendMessage(_files.Handle, LVM_SCROLL, new IntPtr(-100000), IntPtr.Zero);
            SendMessage(_files.Handle, LVM_SCROLL, IntPtr.Zero, new IntPtr(-100000));
        }
        catch { /* 忽略滚动复位失败 */ }
    }

    public MainForm()
    {
        // 界面由 MainForm.Designer.cs 中的 InitializeComponent() 创建，可在 Visual Studio 设计器里直接拖放调整
        InitializeComponent();

        ApplyToolbarButtonStyle();
        ApplySearchBarStyle();
        EnableFileListDoubleBuffering();

        _searchDebounce = new System.Windows.Forms.Timer { Interval = 350 };
        _searchDebounce.Tick += (_, _) =>
        {
            _searchDebounce.Stop();
            StartSearch();
        };

        _files.SmallImageList = _smallIcons;
        _files.LargeImageList = _largeIcons;
        // 填充控件放到最底层，确保它只占据工具栏/状态栏之外的剩余空间
        _split.Panel2.Controls.SetChildIndex(_files, 0);

        WireEvents();
        SetColumns(false);
        BuildContextMenu();
        WireDragAndDrop();

        // 设计时不要读状态、不要枚举目录：设计器只需控件结构，
        // 这些运行时操作既无意义，还可能在 GDI+ 异常的环境里拖垮整个设计表面。
        if (!IsDesignTime)
        {
            LoadState();
        }
        else
        {
            ApplyViewMode();
        }

        Shown += (_, _) =>
        {
            // 设计器里 Shown 也可能触发，同样跳过运行时逻辑
            if (IsDesignTime) return;

            try
            {
                _split.Panel1MinSize = 160;
                _split.Panel2MinSize = Math.Min(620, Math.Max(200, _split.Width - 320));
                int w = Math.Max(_split.Panel1MinSize,
                    Math.Min(_desiredSidebarWidth, _split.Width - _split.Panel2MinSize - _split.SplitterWidth));
                if (w > 0 && w < _split.Width) _split.SplitterDistance = w;
            }
            catch { /* 保留默认宽度 */ }

            // 自适应模式下按最长的标签名确定侧栏宽度
            ApplyTabItemWidth();

            if (_favoritesView) ShowFavorites();
            else LoadDirectory();

            var scrollTimer = new System.Windows.Forms.Timer { Interval = 300 };
            scrollTimer.Tick += (_, _) =>
            {
                scrollTimer.Stop();
                scrollTimer.Dispose();
                ResetListScroll();
                try { if (_files.Items.Count > 0) _files.Items[0].EnsureVisible(); }
                catch { /* 忽略滚动复位失败 */ }
            };
            scrollTimer.Start();
        };
    }

    /* ---------------- 事件绑定（控件与布局在 MainForm.Designer.cs 中） ---------------- */

    /// <summary>
    /// 统一工具栏「前往」「收藏」两个按钮的规格：同为 62×30、AutoSize 关闭、
    /// 上下边距各 1px（使两者落在同一水平基线）、图标统一 16×16 透明底。
    /// 「前往」左侧再留 2px，使它与地址栏之间有一道可见的间隙。
    /// 之所以放在代码里而不是只写进设计器：Visual Studio 重新保存窗体设计器时
    /// 会把 MainForm.Designer.cs 序列化回它自己的状态，这些像素级参数会被覆盖。
    /// 窗体的控件结构与布局仍然完全由 MainForm.Designer.cs 控制，可在设计器里拖放。
    /// </summary>
    private void ApplyToolbarButtonStyle()
    {
        foreach (var btn in new[] { _goButton, _favoriteButton })
        {
            btn.AutoSize = false;
            btn.MinimumSize = new Size(62, 30);
            btn.Size = new Size(62, 30);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderColor = Color.FromArgb(216, 222, 233);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 240, 255);
            btn.ImageAlign = ContentAlignment.MiddleLeft;
            btn.TextAlign = ContentAlignment.MiddleRight;
            btn.UseVisualStyleBackColor = false;
        }
        _goButton.Margin = new Padding(2, 1, 4, 1);
        _favoriteButton.Margin = new Padding(0, 1, 4, 1);
        _goButton.Image = Properties.Resources.icon_go_arrow;
        _favoriteButton.Image = Properties.Resources.RatingBar;
    }

    /// <summary>
    /// ListView 的 DoubleBuffered 是受保护属性，设计器里没有该选项。
    /// 运行时打开双缓冲，避免拖放/刷新时整表重绘产生闪烁。
    /// </summary>
    private void EnableFileListDoubleBuffering()
    {
        try
        {
            var prop = typeof(ListView).GetProperty("DoubleBuffered",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            prop?.SetValue(_files, true, null);
        }
        catch
        {
            // 运行时不支持时保持默认行为，不影响功能
        }
    }

    /// <summary>
    /// 搜索栏的运行时加固：字体、边框、提示文字等细节。
    /// 与 <see cref="ApplyToolbarButtonStyle"/> 同理，这些参数放在代码里是为了
    /// 避免 Visual Studio 重新保存设计器时被覆盖；控件结构与布局仍由设计器控制。
    /// </summary>
    private void ApplySearchBarStyle()
    {
        _searchBar.BackColor = SystemColors.Control;
        _searchLabel.ForeColor = Color.FromArgb(71, 85, 105);
        _searchLabel.TextAlign = ContentAlignment.MiddleLeft;
        _searchBox.BorderStyle = BorderStyle.FixedSingle;
        _searchBox.Font = new Font("Microsoft YaHei UI", 9F);
        _searchRecursive.ForeColor = Color.FromArgb(71, 85, 105);
        _searchRecursive.TextAlign = ContentAlignment.MiddleLeft;
        try
        {
            _searchBox.PlaceholderText = "文件名搜索（非地址栏）：支持 * 与 ? 通配符，例如 *.pdf";
        }
        catch
        {
            // 低版本没有占位符功能，忽略即可
        }
    }

    private void WireEvents()
    {
        // 从资源管理器切换回来时，如果隐藏项目设置发生变化，立即按新设置刷新。
        Activated += (_, _) =>
        {
            if (IsDesignTime || _favoritesView || _activeTab == null) return;
            int mode = FileSearch.ShowHiddenMode;
            if (_lastHiddenMode == mode) return;
            if (_searchMode) StartSearch();
            else LoadDirectory();
        };

        _favoritesButton.Click += (_, _) =>
        {
            if (_favoritesView) SelectTab(_activeTab?.Id);
            else ShowFavorites();
        };
        _newTabButton.Click += (_, _) => NewTab();

        _tabList.SelectedIndexChanged += (_, _) =>
        {
            if (_suppressTabEvent || _tabList.SelectedIndex < 0) return;
            // 从 Items 里取真实对象，而不是用索引去映射 _tabs：
            // 开启「当前标签置顶」时，列表的显示顺序与 _tabs 顺序不同。
            var tab = _tabList.SelectedIndex < _tabList.Items.Count
                ? _tabList.Items[_tabList.SelectedIndex] as TabInfo
                : null;
            if (tab != null) SelectTab(tab.Id);
        };
        _tabList.CloseRequested += (_, id) => CloseTab(id);
        _tabList.RenameRequested += (_, id) => RenameTab(id);
        _tabList.BlankAreaDoubleClicked += (_, _) => ToggleTabAutoWidth();

        _backButton.Click += (_, _) => GoHistory(-1);
        _forwardButton.Click += (_, _) => GoHistory(1);
        _upButton.Click += (_, _) => GoUp();
        _refreshButton.Click += (_, _) =>
        {
            if (_searchMode) StartSearch();
            else if (_favoritesView) RenderFavorites();
            else LoadDirectory();
        };

        NavToolTip.SetToolTip(_backButton, "后退 (Alt+←)");
        NavToolTip.SetToolTip(_forwardButton, "前进 (Alt+→)");
        NavToolTip.SetToolTip(_upButton, "上一级");
        NavToolTip.SetToolTip(_refreshButton, "刷新 (F5)");
        NavToolTip.SetToolTip(_goButton, "跳转到输入的路径 (Enter)；单击地址栏空白处可编辑完整路径");
        NavToolTip.SetToolTip(_favoriteButton, "收藏当前目录或选中项 (Ctrl+D)");
        NavToolTip.SetToolTip(_settingsButton, "打开设置 (Ctrl+, )");

        // 点击地址栏空白处 -> 显示完整路径（Win11 资源管理器行为）
        _breadcrumb.MouseClick += (_, e) =>
        {
            if (_breadcrumb.GetItemAt(e.Location) == null) ShowPathEditor();
        };
        _breadcrumbHost.MouseClick += (_, _) => { if (!_pathBox.Visible) ShowPathEditor(); };
        _breadcrumbHost.SizeChanged += (_, _) => LayoutPathEditor();
        _breadcrumbHost.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.FromArgb(216, 222, 233));
            e.Graphics.DrawRectangle(pen, 0, 0, _breadcrumbHost.Width - 1, _breadcrumbHost.Height - 1);
        };

        _pathBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Navigate(_pathBox.Text);
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                HidePathEditor();
                _files.Focus();
            }
        };
        // 失去焦点即还原成可下拉的面包屑，且不触发导航；
        // 焦点移到「前往」按钮时暂不还原，保留输入内容交给按钮跳转
        _pathBox.Leave += (_, _) =>
            BeginInvoke(new Action(() => { if (ActiveControl != _goButton) HidePathEditor(); }));

        _goButton.Click += (_, _) => Navigate(_pathBox.Text);
        _favoriteButton.Click += (_, _) => ToggleFavorite();

        // 搜索栏：输入即搜（带防抖），回车立即搜，Esc 清空
        _searchBox.TextChanged += (_, _) =>
        {
            if (_suppressSearchEvent) return;
            if (string.IsNullOrWhiteSpace(_searchBox.Text))
            {
                _searchDebounce.Stop();
                ExitSearchMode();
                return;
            }
            _searchDebounce.Stop();
            _searchDebounce.Start();
        };
        _searchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _searchDebounce.Stop();
                StartSearch();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                _searchDebounce.Stop();
                ClearSearchInput();
                ExitSearchMode();
                _files.Focus();
            }
        };
        _searchRecursive.CheckedChanged += (_, _) =>
        {
            if (_suppressSearchEvent) return;
            if (!_searchMode || string.IsNullOrWhiteSpace(_searchBox.Text)) return;
            StartSearch();
        };

        _files.DoubleClick += (_, _) => OpenSelected();
        _files.ItemSelectionChanged += (_, _) => UpdateSelectionStatus();
        _files.MouseDown += (_, e) =>
        {
            if (e.Button != MouseButtons.Right) return;
            var hit = _files.HitTest(e.X, e.Y);
            if (hit.Item != null && !hit.Item.Selected)
            {
                _files.SelectedItems.Clear();
                hit.Item.Selected = true;
                if (_files.Focused) hit.Item.Focused = true;
            }
        };
        _files.ColumnClick += (_, e) =>
        {
            if (e.Column < 0 || e.Column >= _files.Columns.Count) return;
            string name = _files.Columns[e.Column].Text.TrimEnd(' ', '▲', '▼');
            if (_sortColumnName == name) _sortAscending = !_sortAscending;
            else { _sortColumnName = name; _sortAscending = true; }
            _files.ListViewItemSorter = new ListViewEntryComparer(_sortColumnName, _sortAscending);
            _files.Sort();
            ShowSortIndicator();
        };

        _viewButton.Click += (_, _) => ToggleView();
        _settingsButton.Click += (_, _) => ShowSettings();
    }

    /// <summary>打开设置对话框并保存用户选择。</summary>
    private void ShowSettings()
    {
        using var dialog = new SettingsForm(_openFavoriteInNewTab, _tabWidthAutoFitEnabled, _activeTabOnTop);
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        _openFavoriteInNewTab = dialog.OpenFavoriteInNewTab;
        _tabWidthAutoFitEnabled = dialog.TabWidthAutoFitEnabled;
        _activeTabOnTop = dialog.ActiveTabOnTop;
        // 设置里关掉自适应后，若正处于自适应模式则立即恢复为铺满侧栏
        if (!_tabWidthAutoFitEnabled) _tabAutoFit = false;
        // 重建标签列表：让「当前标签置顶」的开启/关闭立即生效
        RefreshTabList();
        SaveState();
        _statusLeft.Text = "设置已保存";
    }

    private void ShowPathEditor()
    {
        _pathBox.Text = _favoritesView ? "收藏夹"
            : IsThisPc(_activeTab?.Path) ? "此电脑"
            : (_activeTab?.Path ?? "");
        // 留 1px 让地址栏边框保持可见
        _breadcrumbHost.Padding = new Padding(1, 1, 1, 1);
        _pathBox.Visible = true;
        _pathBox.BringToFront();
        LayoutPathEditor();
        _pathBox.Focus();
        _pathBox.SelectAll();
    }

    private void HidePathEditor()
    {
        if (!_pathBox.Visible) return;
        _pathBox.Visible = false;
        _breadcrumbHost.Padding = Padding.Empty;
    }

    // 用 EM_SETRECT 收窄编辑区，让单行文字在地址栏里垂直居中，与面包屑文字基线一致
    private void LayoutPathEditor()
    {
        if (!_pathBox.Visible || !_pathBox.IsHandleCreated) return;
        int ch = _pathBox.ClientSize.Height;
        int cw = _pathBox.ClientSize.Width;
        if (ch <= 0 || cw <= 0) return;
        int textH = TextRenderer.MeasureText("国Ag", _pathBox.Font).Height;
        int pad = (ch - textH) / 2;
        if (pad < 1) pad = 1;
        var rc = new NativeRect { Left = 6, Top = pad, Right = cw, Bottom = ch - pad };
        SendMessage(_pathBox.Handle, EM_SETRECT, IntPtr.Zero, ref rc);
        _pathBox.Invalidate();
    }

    private void ToggleView()
    {
        // 列表 → 网格 → 缩略图 → 列表，按钮文字始终表示下一种模式。
        if (!_gridView)
        {
            _gridView = true;
            _thumbnailView = false;
        }
        else if (!_thumbnailView)
        {
            _thumbnailView = true;
        }
        else
        {
            _gridView = false;
            _thumbnailView = false;
        }

        ApplyViewMode();
        RebuildIconListsAndRefresh();
        SaveState();
        // 点击后把焦点交回文件列表，避免状态栏按钮留下焦点虚线框
        BeginInvoke(new Action(() =>
        {
            try { if (!_files.IsDisposed) _files.Focus(); } catch { /* 忽略 */ }
        }));
    }

    private void ApplyViewMode()
    {
        _files.View = _gridView ? View.LargeIcon : View.Details;
        _files.LargeImageList = _thumbnailView ? _thumbnailIcons : _largeIcons;
        _viewButton.Text = !_gridView ? "▦ 网格"
            : _thumbnailView ? "☰ 列表"
            : "▧ 缩略图";
        _viewButton.ToolTipText = _thumbnailView ? "切换到详细列表视图"
            : _gridView ? "切换到缩略图视图" : "切换到大图标网格视图";
    }

    private void RebuildIconListsAndRefresh()
    {
        _smallIcons.Images.Clear();
        _largeIcons.Images.Clear();
        _thumbnailIcons.Images.Clear();
        _iconCache.Clear();

        if (_searchMode) RenderSearchResults();
        else if (_favoritesView) RenderFavorites();
        else RenderEntries();
    }

    private void BuildContextMenu()
    {
        _contextMenu = new ContextMenuStrip();
        _contextMenu.Items.Add("打开", null, (_, _) => OpenSelected());
        _openInNewTabMenuItem = new ToolStripMenuItem("在新标签中打开", null, (_, _) =>
        {
            var item = SelectedItem();
            if (item is FileEntry e && e.IsDir) NewTab(e.Path);
            else if (item is FavoriteItem f && f.IsDir) NewTab(f.Path);
        });
        _contextMenu.Items.Add(_openInNewTabMenuItem);
        _openInExplorerMenuItem = new ToolStripMenuItem("用系统资源管理器打开", null, (_, _) =>
        {
            string p = SelectedPath();
            if (!string.IsNullOrEmpty(p)) OpenInSystemExplorer(p);
        });
        _contextMenu.Items.Add(_openInExplorerMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());

        _copyMenuItem = new ToolStripMenuItem("复制", null, (_, _) => CopySelected())
        { ShortcutKeyDisplayString = "Ctrl+C" };
        _pasteMenuItem = new ToolStripMenuItem("粘贴", null, (_, _) => PasteFiles())
        { ShortcutKeyDisplayString = "Ctrl+V" };
        _deleteMenuItem = new ToolStripMenuItem("删除", null, (_, _) => DeleteSelected())
        { ShortcutKeyDisplayString = "Delete" };
        _contextMenu.Items.Add(_copyMenuItem);
        _contextMenu.Items.Add(_pasteMenuItem);
        _contextMenu.Items.Add(_deleteMenuItem);
        _renameMenuItem = new ToolStripMenuItem("重命名", null, (_, _) => RenameSelected())
        { ShortcutKeyDisplayString = "F2" };
        _contextMenu.Items.Add(_renameMenuItem);
        _contextMenu.Items.Add(new ToolStripSeparator());

        _contextMenu.Items.Add("收藏 / 取消收藏", null, (_, _) => ToggleFavorite());
        _contextMenu.Items.Add("复制路径", null, (_, _) =>
        {
            string p = SelectedPath() ?? (_favoritesView ? null : _activeTab?.Path);
            if (!string.IsNullOrEmpty(p)) Clipboard.SetText(p);
        });
        _contextMenu.Opening += (_, _) => UpdateContextMenuState();
        _files.ContextMenuStrip = _contextMenu;
    }

    /* ---------------- 拖放 ---------------- */

    private int _dragOverFolderIndex = -1;

    private void WireDragAndDrop()
    {
        _files.AllowDrop = true;
        _tabList.AllowDrop = true;
        _files.ItemDrag += FilesItemDrag;
        _files.DragEnter += FilesDragEnter;
        _files.DragOver += FilesDragOver;
        _files.DragLeave += FilesDragLeave;
        _files.DragDrop += FilesDragDrop;
        _tabList.DragEnter += TabDragEnter;
        _tabList.DragOver += TabDragOver;
        _tabList.DragLeave += TabDragLeave;
        _tabList.DragDrop += TabDragDrop;
    }

    private void FilesItemDrag(object sender, ItemDragEventArgs e)
    {
        var paths = SelectedPaths().Where(p => !FileOperations.IsRootPath(p)).ToArray();
        if (paths.Length == 0) return;
        var data = new DataObject(DataFormats.FileDrop, paths);
        // 标准文件数据可被资源管理器和其它支持文件拖放的程序接收。
        _files.DoDragDrop(data, DragDropEffects.Copy | DragDropEffects.Move);
        ClearDragOverFolder();
    }

    private void TabDragEnter(object sender, DragEventArgs e)
    {
        if (!IsFileDrop(e) || _tabList.DropTargetTab is not TabInfo tab) return;
        var paths = ReadDroppedPaths(e);
        e.Effect = FileOperations.CanDropFilesOnDirectory(tab.Path, paths)
            ? (FileOperations.IsSameDirectoryDrop(paths, tab.Path) ? DragDropEffects.Move : DragDropEffects.Copy)
            : DragDropEffects.None;
    }

    private void TabDragOver(object sender, DragEventArgs e)
    {
        int index = _tabList.IndexFromPoint(_tabList.PointToClient(new Point(e.X, e.Y)));
        _tabList.DropTargetIndex = index;
        var tab = _tabList.DropTargetTab;
        var paths = ReadDroppedPaths(e);
        bool canDrop = IsFileDrop(e) && tab != null &&
            FileOperations.CanDropFilesOnDirectory(tab.Path, paths);
        e.Effect = canDrop
            ? (FileOperations.IsSameDirectoryDrop(paths, tab?.Path) ? DragDropEffects.Move : DragDropEffects.Copy)
            : DragDropEffects.None;
    }

    private void TabDragLeave(object sender, EventArgs e)
    {
        _tabList.DropTargetIndex = -1;
    }

    private void TabDragDrop(object sender, DragEventArgs e)
    {
        var tab = _tabList.DropTargetTab;
        _tabList.DropTargetIndex = -1;
        if (tab == null || !IsFileDrop(e)) return;
        var paths = ReadDroppedPaths(e);
        if (FileOperations.CanDropFilesOnDirectory(tab.Path, paths)) DropFilesIntoDirectory(paths, tab.Path, tab.Id);
    }

    private void FilesDragEnter(object sender, DragEventArgs e)
    {
        UpdateFilesDropTarget(e);
    }

    private void FilesDragOver(object sender, DragEventArgs e)
    {
        UpdateFilesDropTarget(e);
    }

    private void UpdateFilesDropTarget(DragEventArgs e)
    {
        var target = GetFilesDropDirectory(e);
        int index = GetDropFolderIndex(e);
        // DragOver 每秒触发多次，只有悬停项变化时才重绘，且只重绘受影响的两行。
        if (index != _dragOverFolderIndex)
        {
            int previous = _dragOverFolderIndex;
            _dragOverFolderIndex = index;
            InvalidateDropFolder(previous);
            InvalidateDropFolder(index);
        }
        var paths = ReadDroppedPaths(e);
        e.Effect = target.CanDrop && IsFileDrop(e) &&
            FileOperations.CanDropFilesOnDirectory(target.Path, paths)
            ? (FileOperations.IsSameDirectoryDrop(paths, target.Path) ? DragDropEffects.Move : DragDropEffects.Copy)
            : DragDropEffects.None;
    }

    private void FilesDragLeave(object sender, EventArgs e)
    {
        ClearDragOverFolder();
    }

    private void FilesDragDrop(object sender, DragEventArgs e)
    {
        var target = GetFilesDropDirectory(e);
        ClearDragOverFolder();
        if (!target.CanDrop || !IsFileDrop(e)) return;
        var paths = ReadDroppedPaths(e);
        if (FileOperations.CanDropFilesOnDirectory(target.Path, paths)) DropFilesIntoDirectory(paths, target.Path, _activeTab?.Id);
    }

    private (bool CanDrop, string Path) GetFilesDropDirectory(DragEventArgs e)
    {
        if (_favoritesView || _searchMode || _activeTab == null || IsThisPc(_activeTab.Path) ||
            !Directory.Exists(_activeTab.Path)) return (false, "");
        int index = GetDropFolderIndex(e);
        if (index >= 0 && _files.Items[index].Tag is FileEntry entry && entry.IsDir)
            return (true, entry.Path);
        return (true, _activeTab.Path);
    }

    private int GetDropFolderIndex(DragEventArgs e)
    {
        var hit = _files.HitTest(_files.PointToClient(new Point(e.X, e.Y)));
        return hit.Item != null && hit.Item.Tag is FileEntry entry && entry.IsDir &&
            !FileOperations.IsRootPath(entry.Path) ? hit.Item.Index : -1;
    }

    private void ClearDragOverFolder()
    {
        if (_dragOverFolderIndex < 0) return;
        int previous = _dragOverFolderIndex;
        _dragOverFolderIndex = -1;
        InvalidateDropFolder(previous);
    }

    private void InvalidateDropFolder(int index)
    {
        if (index < 0 || index >= _files.Items.Count) return;
        var rect = _files.GetItemRect(index);
        rect.Inflate(2, 2);
        _files.Invalidate(rect);
    }

    private static bool IsFileDrop(DragEventArgs e) => e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop);

    private static string[] ReadDroppedPaths(DragEventArgs e)
    {
        try
        {
            object raw = e.Data?.GetData(DataFormats.FileDrop);
            IEnumerable<string> paths = raw switch
            {
                string[] array => array,
                StringCollection collection => collection.Cast<string>(),
                _ => Array.Empty<string>()
            };
            return paths.Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
        }
        catch { return Array.Empty<string>(); }
    }

    private async void DropFilesIntoDirectory(IEnumerable<string> paths, string targetDirectory, string tabId)
    {
        string[] sources = paths.Where(p => !FileOperations.IsRootPath(p)).ToArray();
        if (sources.Length == 0) return;
        // 同目录拖放是移动（不生成副本），跨目录仍按复制处理。
        bool move = FileOperations.IsSameDirectoryDrop(sources, targetDirectory);
        string action = move ? "移动" : "复制";
        UseWaitCursor = true;
        _statusLeft.Text = $"正在{action} {sources.Length} 个项目到 {targetDirectory}…";
        try
        {
            var result = await Task.Run(() => move
                ? FileOperations.Move(sources, targetDirectory)
                : FileOperations.Paste(sources, targetDirectory));
            if (IsDisposed) return;
            bool stillThere = _tabs.Any(t => t.Id == tabId &&
                string.Equals(t.Path, targetDirectory, StringComparison.OrdinalIgnoreCase));
            if (stillThere && !_favoritesView && !_searchMode && _activeTab?.Id == tabId)
            {
                _pendingSelectPath = result.Destinations.FirstOrDefault();
                LoadDirectory();
            }
            _statusLeft.Text = result.Errors.Count == 0
                ? $"已{action} {result.SuccessCount} 个项目"
                : $"{action}完成：成功 {result.SuccessCount} 个，失败 {result.Errors.Count} 个";
            ShowOperationErrors($"{action}完成，但以下项目失败", result.Errors);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                MessageBox.Show(this, $"{action}失败：\n" + ex.Message, "资源管理器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed) UseWaitCursor = false;
        }
    }

    /* ---------------- 复制 / 粘贴 / 删除 ---------------- */

    private List<string> SelectedPaths()
    {
        var paths = new List<string>();
        foreach (ListViewItem item in _files.SelectedItems)
        {
            string path = item.Tag switch
            {
                FileEntry e => e.Path,
                FavoriteItem f => f.Path,
                _ => null
            };
            if (!string.IsNullOrEmpty(path) && !paths.Contains(path, StringComparer.OrdinalIgnoreCase))
                paths.Add(path);
        }
        return paths;
    }

    private void UpdateContextMenuState()
    {
        var paths = SelectedPaths();
        bool editable = paths.Count > 0 && paths.All(p => !FileOperations.IsRootPath(p));
        _copyMenuItem.Enabled = editable;
        _deleteMenuItem.Enabled = editable;
        _renameMenuItem.Enabled = paths.Count == 1 && editable;
        // 只有单选文件夹才显示「在新标签中打开」；文件、空白区域和多选时隐藏。
        bool isFolder = paths.Count == 1 && SelectedItem() switch
        {
            FileEntry e => e.IsDir,
            FavoriteItem f => f.IsDir,
            _ => false
        };
        _openInNewTabMenuItem.Visible = isFolder;
        _openInExplorerMenuItem.Visible = isFolder;
        _pasteMenuItem.Enabled = CanPaste();
    }

    private bool CanPaste()
    {
        if (_favoritesView || _searchMode || _activeTab == null || IsThisPc(_activeTab.Path)) return false;
        if (!Directory.Exists(_activeTab.Path)) return false;
        try { return Clipboard.ContainsFileDropList(); }
        catch { return false; }
    }

    private void CopySelected()
    {
        var paths = SelectedPaths().Where(p => !FileOperations.IsRootPath(p)).ToList();
        if (paths.Count == 0) return;
        try
        {
            var files = new StringCollection();
            foreach (string path in paths) files.Add(path);
            // 剪贴板偶尔被其它程序占用，短暂重试，避免直接弹错。
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    Clipboard.SetFileDropList(files);
                    break;
                }
                catch (System.Runtime.InteropServices.ExternalException) when (attempt < 9)
                {
                    Thread.Sleep(100);
                }
            }
            _statusLeft.Text = $"已复制 {paths.Count} 个项目到剪贴板";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法写入剪贴板：\n" + ex.Message, "资源管理器",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async void PasteFiles()
    {
        if (!CanPaste()) return;
        string target = _activeTab.Path;
        string[] sources;
        try
        {
            sources = Clipboard.GetFileDropList().Cast<string>()
                .Where(p => !string.IsNullOrWhiteSpace(p)).ToArray();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法读取剪贴板：\n" + ex.Message, "资源管理器",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (sources.Length == 0) return;

        UseWaitCursor = true;
        _statusLeft.Text = $"正在粘贴 {sources.Length} 个项目到 {target}…";
        try
        {
            var result = await Task.Run(() => FileOperations.Paste(sources, target));
            if (IsDisposed) return;

            // 操作期间用户可能已切到别的目录：只在仍位于目标目录时刷新并选中新项目。
            if (!_favoritesView && !_searchMode &&
                string.Equals(_activeTab?.Path, target, StringComparison.OrdinalIgnoreCase))
            {
                if (result.Destinations.Count > 0) _pendingSelectPath = result.Destinations[0];
                LoadDirectory();
            }

            _statusLeft.Text = result.Errors.Count == 0
                ? $"已粘贴 {result.SuccessCount} 个项目"
                : $"粘贴完成：成功 {result.SuccessCount} 个，失败 {result.Errors.Count} 个";
            ShowOperationErrors("粘贴完成，但以下项目失败", result.Errors);
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
                MessageBox.Show(this, "粘贴失败：\n" + ex.Message, "资源管理器",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (!IsDisposed) UseWaitCursor = false;
        }
    }

    private void DeleteSelected()
    {
        var paths = SelectedPaths().Where(p => !FileOperations.IsRootPath(p)).ToList();
        if (paths.Count == 0) return;
        string what = paths.Count == 1
            ? $"“{Path.GetFileName(paths[0].TrimEnd('\\'))}”"
            : $"选中的 {paths.Count} 个项目";
        var answer = MessageBox.Show(this,
            $"确定将{what}移到回收站吗？\n\n此操作可通过回收站还原。",
            "删除", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
        if (answer != DialogResult.Yes) return;

        int success = 0;
        var errors = new List<string>();
        UseWaitCursor = true;
        try
        {
            foreach (string path in paths)
            {
                int code = FileOperations.SendToRecycleBin(path);
                if (code == 0) success++;
                else errors.Add($"{Path.GetFileName(path.TrimEnd('\\'))}：删除失败（错误码 0x{code:X8}）");
            }
        }
        catch (Exception ex)
        {
            errors.Add(ex.Message);
        }
        finally
        {
            UseWaitCursor = false;
        }

        RepairTabPathsAfterDelete();
        if (_searchMode) StartSearch();
        else if (_favoritesView) RenderFavorites();
        else LoadDirectory();
        SaveState();

        _statusLeft.Text = success > 0 ? $"已将 {success} 个项目移到回收站" : "未删除任何项目";
        ShowOperationErrors("删除完成，但以下项目失败", errors);
    }

    /* ---------------- 重命名 ---------------- */

    private void RenameSelected()
    {
        string source = SelectedPaths().FirstOrDefault();
        if (string.IsNullOrEmpty(source) || FileOperations.IsRootPath(source)) return;
        bool isDir = Directory.Exists(source);
        string oldName = Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar));
        string directory = Path.GetDirectoryName(source.TrimEnd(Path.DirectorySeparatorChar)) ?? "";

        using var dialog = new RenameForm(oldName);
        if (isDir) dialog.Text = "重命名文件夹";
        else dialog.Text = "重命名文件";
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        string newName = dialog.NewName;
        if (string.Equals(newName, oldName, StringComparison.OrdinalIgnoreCase)) return;
        // 文件默认只选中主文件名，保留扩展名；用户若删除扩展名，仍按资源管理器的规则允许。
        try
        {
            string destination = FileOperations.Rename(source, newName);
            if (string.Equals(destination, source, StringComparison.OrdinalIgnoreCase)) return;
            ReplaceRenamedPath(source, destination);
            SaveState();

            if (_searchMode) StartSearch();
            else if (_favoritesView) RenderFavorites();
            else
            {
                _pendingSelectPath = destination;
                LoadDirectory();
            }
            _statusLeft.Text = $"已重命名为“{newName}”";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "重命名失败：\n" + ex.Message, "资源管理器",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>同步已打开标签页和收藏夹中的旧路径；仅匹配完整路径段，避免误改同名前缀目录。</summary>
    private void ReplaceRenamedPath(string oldPath, string newPath)
    {
        string oldFull = Path.GetFullPath(oldPath).TrimEnd(Path.DirectorySeparatorChar);
        string newFull = Path.GetFullPath(newPath).TrimEnd(Path.DirectorySeparatorChar);
        string Map(string path)
        {
            if (string.IsNullOrEmpty(path) || IsThisPc(path)) return path;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar);
                if (string.Equals(full, oldFull, StringComparison.OrdinalIgnoreCase)) return newFull;
                if (full.StartsWith(oldFull + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    return newFull + full[oldFull.Length..];
            }
            catch { /* 保留无法规范化的历史路径 */ }
            return path;
        }

        foreach (var tab in _tabs)
        {
            tab.Path = Map(tab.Path);
            tab.History = tab.History.Select(Map).ToList();
            if (!tab.CustomName) tab.Name = LocationName(tab.Path);
        }
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var favorite in _favorites)
        {
            favorite.Path = Map(favorite.Path);
            favorite.Name = Path.GetFileName(favorite.Path.TrimEnd(Path.DirectorySeparatorChar));
        }
        _favorites.RemoveAll(f => !seen.Add(f.Path));
        RefreshTabList();
    }

    private void RepairTabPathsAfterDelete()
    {
        bool changed = false;
        foreach (var tab in _tabs)
        {
            if (IsThisPc(tab.Path) || Directory.Exists(tab.Path) || File.Exists(tab.Path)) continue;
            string current = tab.Path;
            while (!string.IsNullOrEmpty(current) && !Directory.Exists(current))
                current = Path.GetDirectoryName(current);
            if (string.IsNullOrEmpty(current)) current = ThisPcPath;

            tab.Path = current;
            tab.History = new List<string> { current };
            tab.Index = 0;
            if (!tab.CustomName) tab.Name = LocationName(current);
            changed = true;
        }
        if (changed) RefreshTabList();
    }

    private void ShowOperationErrors(string title, List<string> errors)
    {
        if (errors.Count == 0) return;
        string detail = string.Join("\n", errors.Take(8));
        if (errors.Count > 8) detail += $"\n…另有 {errors.Count - 8} 项失败";
        MessageBox.Show(this, title + "：\n\n" + detail, "资源管理器",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private void SetColumns(bool favorites, bool search = false)
    {
        _files.Columns.Clear();
        if (favorites)
        {
            _files.Columns.Add("名称", 320);
            _files.Columns.Add("收藏时间", 160);
            _files.Columns.Add("类型", 90);
            _files.Columns.Add("路径", 420);
        }
        else if (search)
        {
            _files.Columns.Add("名称", 340);
            _files.Columns.Add("位置", 300);
            _files.Columns.Add("修改日期", 160);
            _files.Columns.Add("类型", 80);
            _files.Columns.Add("大小", 90);
        }
        else
        {
            _files.Columns.Add("名称", 360);
            _files.Columns.Add("修改日期", 160);
            _files.Columns.Add("类型", 90);
            _files.Columns.Add("大小", 100);
        }
        ShowSortIndicator();
    }

    /// <summary>在当前表头显示升序 / 降序标记。</summary>
    private void ShowSortIndicator()
    {
        foreach (ColumnHeader column in _files.Columns)
        {
            string name = column.Text.TrimEnd(' ', '▲', '▼');
            column.Text = name == _sortColumnName
                ? name + (_sortAscending ? " ▲" : " ▼")
                : name;
        }
    }

    /// <summary>按当前表头设置重排 ListView；网格/缩略图视图不排序。</summary>
    private void SortListView()
    {
        if (_files.View != View.Details || string.IsNullOrEmpty(_sortColumnName)) return;
        _files.ListViewItemSorter = new ListViewEntryComparer(_sortColumnName, _sortAscending);
        _files.Sort();
    }

    /* ---------------- 文件搜索 ---------------- */

    /// <summary>搜索结果最多显示多少条，超出部分不再收集，避免卡住界面。</summary>
    private const int MaxSearchResults = 5000;

    /// <summary>程序内部清空搜索框（不触发搜索事件）。</summary>
    private void ClearSearchInput()
    {
        _suppressSearchEvent = true;
        if (_searchBox.Text.Length > 0) _searchBox.Clear();
        _suppressSearchEvent = false;
    }

    /// <summary>终止当前正在进行的搜索。</summary>
    private void CancelSearch()
    {
        try { _searchCts?.Cancel(); }
        catch { /* 忽略 */ }
        _searchCts?.Dispose();
        _searchCts = null;
        _searchDebounce?.Stop();
    }

    /// <summary>退出搜索模式，并把文件列表恢复成普通的目录/收藏夹视图。</summary>
    private void ExitSearchMode()
    {
        CancelSearch();
        bool wasSearching = _searchMode;
        _searchMode = false;
        _searchEntries.Clear();
        if (!wasSearching) return;
        if (_favoritesView) RenderFavorites();
        else LoadDirectory();
    }

    /// <summary>开始搜索：在当前目录（可选含子目录）下按文件名匹配。</summary>
    private void StartSearch()
    {
        string keyword = (_searchBox.Text ?? "").Trim();
        if (keyword.Length == 0) { ExitSearchMode(); return; }

        string current = _activeTab?.Path ?? "";
        _lastHiddenMode = FileSearch.ShowHiddenMode;
        List<string> roots;
        if (IsThisPc(current))
        {
            // 在「此电脑」下搜索时，遍历所有就绪的本地固定磁盘
            roots = FileSearch.GetSearchableDrives();
        }
        else if (Directory.Exists(current))
        {
            roots = new List<string> { current };
        }
        else
        {
            _statusLeft.Text = "当前目录不可访问，无法搜索";
            return;
        }
        if (roots.Count == 0)
        {
            _statusLeft.Text = "没有可搜索的磁盘";
            return;
        }

        CancelSearch();
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        var token = cts.Token;
        int generation = ++_searchGeneration;

        bool recursive = _searchRecursive.Checked;
        _searchMode = true;
        _searchEntries.Clear();
        SetColumns(false, search: true);
        _files.Items.Clear();
        _statusLeft.Text = $"正在搜索 “{keyword}” …";

        var timer = System.Diagnostics.Stopwatch.StartNew();
        Task.Run(() => RunSearch(roots, keyword, recursive, token, generation, timer), token);
    }

    /// <summary>后台线程：遍历目录并收集匹配项，分批回填到界面。</summary>
    private void RunSearch(List<string> roots, string keyword, bool recursive,
        CancellationToken token, int generation, System.Diagnostics.Stopwatch timer)
    {
        int found = 0;
        bool truncated = false;
        var batch = new List<FileEntry>();

        try
        {
            foreach (string root in roots)
            {
                foreach (var hit in FileSearch.Enumerate(root, recursive, token))
                {
                    string name = Path.GetFileName(hit.Path);
                    if (!FileSearch.IsMatch(name, keyword)) continue;

                    batch.Add(BuildSearchEntry(hit, name, root));
                    found++;

                    if (batch.Count >= 200)
                    {
                        var payload = batch.ToArray();
                        batch.Clear();
                        PostSearchResults(payload, generation, found, false, false, timer);
                    }
                    if (found >= MaxSearchResults) { truncated = true; break; }
                }
                if (truncated) break;
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("搜索失败: " + ex.Message);
        }

        PostSearchResults(batch.ToArray(), generation, found, true, truncated, timer);
    }

    /// <summary>把一条命中记录转换成列表项（顺带取大小与修改时间）。</summary>
    private static FileEntry BuildSearchEntry(FileSearch.Hit hit, string name, string root)
    {
        var entry = new FileEntry { Name = name, Path = hit.Path, IsDir = hit.IsDir };
        try
        {
            if (hit.IsDir)
            {
                var di = new DirectoryInfo(hit.Path);
                entry.Modified = di.LastWriteTime;
            }
            else
            {
                var fi = new FileInfo(hit.Path);
                entry.Extension = fi.Extension.ToLowerInvariant();
                entry.Size = fi.Length;
                entry.Modified = fi.LastWriteTime;
            }
        }
        catch { /* 取不到就留空 */ }

        try
        {
            string dir = Path.GetDirectoryName(hit.Path);
            if (!string.IsNullOrEmpty(dir))
            {
                string rel = Path.GetRelativePath(root, dir);
                entry.Location = rel == "." ? "" : rel;
            }
        }
        catch { /* 取不到就留空 */ }
        return entry;
    }

    /// <summary>把一批搜索结果回填到文件列表（跨线程调用，统一切回 UI 线程）。</summary>
    private void PostSearchResults(FileEntry[] items, int generation, int found,
        bool done, bool truncated, System.Diagnostics.Stopwatch timer)
    {
        if (IsDisposed || _files.IsDisposed) return;
        try
        {
            BeginInvoke(new Action(() => ApplySearchResults(items, generation, found, done, truncated, timer)));
        }
        catch (InvalidOperationException) { /* 窗体正在关闭 */ }
    }

    private void ApplySearchResults(FileEntry[] items, int generation, int found,
        bool done, bool truncated, System.Diagnostics.Stopwatch timer)
    {
        if (generation != _searchGeneration || !_searchMode) return;

        _searchEntries.AddRange(items);

        // 增量回填：只把这一批新结果追加到列表，避免每批都重建整个列表
        _files.BeginUpdate();
        foreach (var e in items)
        {
            var item = new ListViewItem(e.Name, GetIconIndex(e.IsDir, e.Extension, e.Path)) { Tag = e };
            item.SubItems.Add(e.Location);
            item.SubItems.Add(e.Modified > DateTime.MinValue ? e.Modified.ToString("yyyy-MM-dd HH:mm") : "");
            item.SubItems.Add(e.IsDir ? "文件夹" : (e.Extension.Length > 1 ? e.Extension[1..].ToUpperInvariant() : "文件"));
            item.SubItems.Add(e.IsDir ? "" : FormatSize(e.Size));
            _files.Items.Add(item);
        }
        _files.EndUpdate();
        SortListView();

        if (done)
        {
            // 全部收集完后按名称排序，便于查看
            var sorted = new List<FileEntry>(_searchEntries);
            sorted.Sort((a, b) =>
            {
                if (a.IsDir != b.IsDir) return a.IsDir ? -1 : 1;
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            _searchEntries.Clear();
            _searchEntries.AddRange(sorted);

            RenderSearchResults();

            string tip = truncated ? $"（已达 {MaxSearchResults} 条上限，结果可能不完整）" : "";
            _statusLeft.Text = $"找到 {found} 项（用时 {timer.Elapsed.TotalSeconds:F2} 秒）{tip}";
        }
        else
        {
            _statusLeft.Text = $"正在搜索…已找到 {found} 项";
        }
    }

    /// <summary>按当前图标/缩略图模式重建搜索结果列表。</summary>
    private void RenderSearchResults()
    {
        _files.BeginUpdate();
        _files.Items.Clear();
        foreach (var e in _searchEntries)
        {
            var item = new ListViewItem(e.Name, GetIconIndex(e.IsDir, e.Extension, e.Path)) { Tag = e };
            item.SubItems.Add(e.Location);
            item.SubItems.Add(e.Modified > DateTime.MinValue ? e.Modified.ToString("yyyy-MM-dd HH:mm") : "");
            item.SubItems.Add(e.IsDir ? "文件夹" : (e.Extension.Length > 1 ? e.Extension[1..].ToUpperInvariant() : "文件"));
            item.SubItems.Add(e.IsDir ? "" : FormatSize(e.Size));
            _files.Items.Add(item);
        }
        _files.EndUpdate();
        SortListView();
        ResetListScroll();
    }

    /// <summary>双击搜索结果：目录直接进入，文件使用系统关联程序打开。</summary>
    private void OpenSearchResult()
    {
        if (SelectedItem() is not FileEntry e) return;
        if (e.IsDir) Navigate(e.Path);
        else OpenExternal(e.Path);
    }

    /* ---------------- 状态持久化 ---------------- */

    private void LoadState()
    {
        try
        {
            // 改名迁移：新文件不存在但旧文件存在时，先把旧文件搬到新位置
            if (!File.Exists(_stateFile) && File.Exists(_legacyStateFile))
            {
                string newDir = Path.GetDirectoryName(_stateFile);
                if (!string.IsNullOrEmpty(newDir)) Directory.CreateDirectory(newDir);
                File.Copy(_legacyStateFile, _stateFile, true);
            }

            if (File.Exists(_stateFile))
            {
                var state = JsonSerializer.Deserialize<AppState>(File.ReadAllText(_stateFile));
                if (state != null)
                {
                    _tabs.AddRange(state.Tabs ?? new List<TabInfo>());
                    _favorites.AddRange(state.Favorites ?? new List<FavoriteItem>());
                    _gridView = state.GridView;
                    _thumbnailView = state.ThumbnailView && state.GridView;
                    _desiredSidebarWidth = state.SidebarWidth > 0 ? state.SidebarWidth : 224;
                    _openFavoriteInNewTab = state.OpenFavoriteInNewTab;
                    _tabWidthAutoFitEnabled = state.TabWidthAutoFitEnabled;
                    _tabAutoFit = state.TabWidthAutoFit;
                    _activeTabOnTop = state.ActiveTabOnTop;
                    _activeTab = _tabs.Find(t => t.Id == state.ActiveTabId) ?? _tabs.FirstOrDefault();
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("加载状态失败: " + ex.Message);
        }

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (_tabs.Count == 0)
            _tabs.Add(new TabInfo { Name = new DirectoryInfo(home).Name, Path = home, History = new List<string> { home }, Index = 0 });

        _activeTab ??= _tabs[0];
        foreach (var tab in _tabs)
        {
            if (tab.History == null || tab.History.Count == 0 || string.IsNullOrEmpty(tab.Path))
            {
                tab.Path = home;
                tab.History = new List<string> { home };
                tab.Index = 0;
            }
            if (tab.Index < 0 || tab.Index >= tab.History.Count) tab.Index = tab.History.Count - 1;
            tab.Path = tab.History[tab.Index];
            if (!IsThisPc(tab.Path) && !Directory.Exists(tab.Path) && !File.Exists(tab.Path)) tab.Path = home;
        }

        ApplyViewMode();
        RefreshTabList();
    }

    private void SaveState()
    {
        try
        {
            var dir = Path.GetDirectoryName(_stateFile);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var state = new AppState
            {
                Tabs = _tabs,
                ActiveTabId = _activeTab?.Id ?? "",
                Favorites = _favorites,
                GridView = _gridView,
                ThumbnailView = _thumbnailView,
                SidebarWidth = _split.SplitterDistance > 0 ? _split.SplitterDistance : _desiredSidebarWidth,
                OpenFavoriteInNewTab = _openFavoriteInNewTab,
                TabWidthAutoFitEnabled = _tabWidthAutoFitEnabled,
                TabWidthAutoFit = _tabAutoFit,
                ActiveTabOnTop = _activeTabOnTop
            };
            File.WriteAllText(_stateFile, JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine("保存状态失败: " + ex.Message);
        }
    }

    /* ---------------- 标签操作 ---------------- */

    private void RefreshTabList()
    {
        _suppressTabEvent = true;
        _tabList.Items.Clear();

        // 「当前标签置顶」开启时，把正在浏览的标签排到第一位。
        // 只改变显示顺序，不动 _tabs 的真实顺序和持久化数据，
        // 因此取消勾选后可以立刻恢复用户原有的标签排列。
        List<TabInfo> display = _tabs;
        if (_activeTabOnTop && !_favoritesView && _activeTab != null &&
            _tabs.FindIndex(t => t.Id == _activeTab.Id) > 0)
        {
            display = new List<TabInfo>(_tabs.Count) { _activeTab };
            foreach (var t in _tabs)
                if (!ReferenceEquals(t, _activeTab)) display.Add(t);
        }

        foreach (var t in display) _tabList.Items.Add(t);
        int i = display.FindIndex(t => t.Id == _activeTab?.Id);
        if (i >= 0 && i < _tabList.Items.Count) _tabList.SelectedIndex = i;
        _tabList.SetActive(_favoritesView ? "" : _activeTab?.Id ?? "");
        _favoritesButton.BackColor = _favoritesView ? AccentSoft : Color.Transparent;
        _favoritesButton.ForeColor = _favoritesView ? Accent : Color.FromArgb(71, 85, 105);
        _suppressTabEvent = false;
        ApplyTabItemWidth();
    }

    /// <summary>按最长的标签名计算标签的绘制宽度，并让侧栏宽度同步自适应。</summary>
    private void ApplyTabItemWidth()
    {
        if (!_tabAutoFit)
        {
            _tabList.MaxItemWidth = 0;
            return;
        }

        int maxText = 0;
        using (var font = new Font(_tabList.Font.FontFamily, 9f, FontStyle.Bold))
        {
            foreach (var t in _tabs)
            {
                int w = TextRenderer.MeasureText(t.DisplayName, font).Width;
                if (w > maxText) maxText = w;
            }
        }
        if (maxText <= 0)
        {
            _tabList.MaxItemWidth = 0;
            return;
        }

        // 14(左内边距) + 18(文件夹图标) + 8(图标与文字间距) + 文字 + 31(关闭按钮区) + 6(右侧留白)
        int required = 14 + 18 + 8 + maxText + 31 + 6;
        _tabList.MaxItemWidth = required;

        // 侧栏同步加宽，保证最长的名称能完整显示出来
        try
        {
            int minSide = Math.Max(_split.Panel1MinSize, 160);
            int maxSide = _split.Width - _split.Panel2MinSize - _split.SplitterWidth;
            if (maxSide < minSide) maxSide = minSide;
            int needed = required + 16; // 侧栏左右留白
            if (needed < minSide) needed = minSide;
            if (needed > maxSide) needed = maxSide;

            if (_split.IsHandleCreated && Math.Abs(_split.SplitterDistance - needed) > 1)
            {
                _split.SplitterDistance = needed;
                _desiredSidebarWidth = needed;
            }
        }
        catch { /* 保留当前侧栏宽度 */ }
    }

    /// <summary>双击标签栏空白处：在「按最长名称自适应」与「铺满侧栏」之间切换。</summary>
    private void ToggleTabAutoWidth()
    {
        if (!_tabWidthAutoFitEnabled)
        {
            _statusLeft.Text = "「双击空白处自适应标签宽度」未启用，可在工具栏「设置」中开启";
            return;
        }
        _tabAutoFit = !_tabAutoFit;
        ApplyTabItemWidth();
        SaveState();
        _statusLeft.Text = _tabAutoFit ? "标签页宽度已按最长名称自适应" : "标签页宽度已恢复为铺满侧栏";
    }

    private void SelectTab(string id)
    {
        var tab = _tabs.Find(t => t.Id == id);
        if (tab == null) return;
        _activeTab = tab;
        _favoritesView = false;
        RefreshTabList();
        SaveState();
        LoadDirectory();
    }

    private void NewTab(string path = null)
    {
        string p = path;
        if (string.IsNullOrEmpty(p) || (!IsThisPc(p) && !Directory.Exists(p) && !File.Exists(p)))
            p = _activeTab?.Path ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        var tab = new TabInfo
        {
            Name = LocationName(p),
            Path = p,
            History = new List<string> { p },
            Index = 0
        };
        _tabs.Add(tab);
        _activeTab = tab;
        _favoritesView = false;
        RefreshTabList();
        SaveState();
        if (IsThisPc(p) || Directory.Exists(p))
            LoadDirectory();
        else
        {
            UpdateChrome();
            OpenPreview(new FileEntry { Path = p, Name = Path.GetFileName(p), Extension = Path.GetExtension(p) });
        }
    }

    private void CloseTab(string id)
    {
        int i = _tabs.FindIndex(t => t.Id == id);
        if (i < 0) return;
        bool closingActive = _activeTab?.Id == id;
        _tabs.RemoveAt(i);
        if (_tabs.Count == 0)
        {
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            _tabs.Add(new TabInfo { Name = new DirectoryInfo(home).Name, Path = home, History = new List<string> { home }, Index = 0 });
        }
        if (closingActive)
            _activeTab = _tabs[Math.Min(i, _tabs.Count - 1)];

        _favoritesView = false;
        RefreshTabList();
        SaveState();
        LoadDirectory();
    }

    private void RenameTab(string id)
    {
        var tab = _tabs.Find(t => t.Id == id);
        if (tab == null) return;
        using var dialog = new InputDialog("重命名标签", tab.DisplayName);
        if (dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.Value))
        {
            tab.Name = dialog.Value.Trim();
            tab.CustomName = true;
            RefreshTabList();
            SaveState();
        }
    }

    /* ---------------- 导航与内容 ---------------- */

    private static string NormalizePath(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        string s = raw.Trim().Replace('/', '\\');
        if (!s.StartsWith(@"\\", StringComparison.Ordinal))
            while (s.Contains(@"\\")) s = s.Replace(@"\\", @"\");
        if (s.Length == 2 && s[1] == ':') s += '\\';
        try { return Path.GetFullPath(s); }
        catch { return s; }
    }

    private void Navigate(string rawPath, TabInfo tab = null)
    {
        string typed = (rawPath ?? "").Trim();
        if (typed.Equals("此电脑", StringComparison.Ordinal)) rawPath = ThisPcPath;
        else if (typed.Equals("收藏夹", StringComparison.Ordinal))
        {
            HidePathEditor();
            ShowFavorites();
            return;
        }

        string p = NormalizePath(rawPath);
        if (IsThisPc(rawPath)) p = ThisPcPath;
        if (string.IsNullOrEmpty(p)) return;
        tab ??= _activeTab;
        if (tab == null) return;

        if (IsThisPc(p))
        {
            _favoritesView = false;
            tab.Path = p;
            if (!tab.CustomName) tab.Name = "此电脑";
            if (tab.History.Count == 0 || tab.History[tab.Index] != p)
            {
                tab.History = tab.History.Take(tab.Index + 1).ToList();
                tab.History.Add(p);
                tab.Index = tab.History.Count - 1;
            }
            RefreshTabList();
            SaveState();
            LoadDirectory();
            return;
        }

        if (File.Exists(p))
        {
            OpenPreview(new FileEntry { Path = p, Name = Path.GetFileName(p), Extension = Path.GetExtension(p) });
            return;
        }
        if (!Directory.Exists(p))
        {
            MessageBox.Show(this, "路径不存在或无法访问：\n" + p, "资源管理器", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _favoritesView = false;
        tab.Path = p;
        if (!tab.CustomName) tab.Name = LocationName(p);

        if (tab.History.Count == 0 || tab.History[tab.Index] != p)
        {
            tab.History = tab.History.Take(tab.Index + 1).ToList();
            tab.History.Add(p);
            tab.Index = tab.History.Count - 1;
        }

        RefreshTabList();
        SaveState();
        LoadDirectory();
    }

    private void GoHistory(int delta)
    {
        if (_activeTab == null) return;
        int i = _activeTab.Index + delta;
        if (i < 0 || i >= _activeTab.History.Count) return;
        _activeTab.Index = i;
        _activeTab.Path = _activeTab.History[i];
        _favoritesView = false;
        SaveState();
        LoadDirectory();
    }

    private void GoUp()
    {
        if (_activeTab == null) return;
        string p = _activeTab.Path.TrimEnd('\\');
        if (IsThisPc(p)) return;
        // 盘符根目录的上一级就是「此电脑」
        if (p.Length == 2 && p[1] == ':') { Navigate(ThisPcPath); return; }
        var parent = Directory.GetParent(p);
        if (parent != null) Navigate(parent.FullName);
        else Navigate(ThisPcPath);
    }

    private static void AddSpecialEntry(List<FileEntry> list, string name, Environment.SpecialFolder folder)
    {
        string path = Environment.GetFolderPath(folder);
        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            list.Add(new FileEntry { Name = name, Path = path, IsDir = true });
    }

    private static void AddSpecialEntry(List<FileEntry> list, string name, Environment.SpecialFolder folder, string sub)
    {
        string path = Path.Combine(Environment.GetFolderPath(folder), sub);
        if (Directory.Exists(path)) list.Add(new FileEntry { Name = name, Path = path, IsDir = true });
    }

    private void LoadDirectory()
    {
        if (_activeTab == null) return;
        _favoritesView = false;
        // 回到普通目录视图：取消正在进行的搜索并清空搜索框
        CancelSearch();
        _searchMode = false;
        _searchEntries.Clear();
        ClearSearchInput();
        _lastHiddenMode = FileSearch.ShowHiddenMode;
        var list = new List<FileEntry>();
        if (IsThisPc(_activeTab.Path))
        {
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    string label = "";
                    try { if (!string.IsNullOrWhiteSpace(drive.VolumeLabel)) label = drive.VolumeLabel; }
                    catch { /* 驱动器不可用 */ }
                    string root = drive.Name.TrimEnd('\\');
                    list.Add(new FileEntry
                    {
                        Name = string.IsNullOrEmpty(label) ? root : $"{label} ({root})",
                        Path = drive.RootDirectory.FullName, IsDir = true
                    });
                }
                AddSpecialEntry(list, "用户文件夹", Environment.SpecialFolder.UserProfile);
                AddSpecialEntry(list, "桌面", Environment.SpecialFolder.DesktopDirectory);
                AddSpecialEntry(list, "文档", Environment.SpecialFolder.MyDocuments);
                AddSpecialEntry(list, "下载", Environment.SpecialFolder.UserProfile, "Downloads");
                AddSpecialEntry(list, "图片", Environment.SpecialFolder.MyPictures);
                AddSpecialEntry(list, "音乐", Environment.SpecialFolder.MyMusic);
                AddSpecialEntry(list, "视频", Environment.SpecialFolder.MyVideos);
                _statusLeft.Text = "就绪";
            }
            catch (Exception ex)
            {
                _statusLeft.Text = "无法读取此电脑：" + ex.Message;
            }
        }
        else
        {
            try
            {
                if (!Directory.Exists(_activeTab.Path)) throw new DirectoryNotFoundException(_activeTab.Path);
                foreach (string p in Directory.GetFileSystemEntries(_activeTab.Path))
                {
                    FileAttributes attrs = File.GetAttributes(p);
                    if (!FileSearch.IsVisible(attrs, _lastHiddenMode)) continue;
                    bool dir = (attrs & FileAttributes.Directory) != 0;
                    if (dir)
                    {
                        var di = new DirectoryInfo(p);
                        list.Add(new FileEntry { Name = di.Name, Path = p, IsDir = true, Modified = di.LastWriteTime });
                    }
                    else
                    {
                        var fi = new FileInfo(p);
                        list.Add(new FileEntry
                        {
                            Name = fi.Name, Path = p, IsDir = false,
                            Extension = fi.Extension.ToLowerInvariant(), Size = fi.Length, Modified = fi.LastWriteTime
                        });
                    }
                }
                _statusLeft.Text = "就绪";
            }
            catch (Exception ex)
            {
                _statusLeft.Text = "无法读取目录：" + ex.Message;
            }
        }

        list.Sort((a, b) =>
        {
            if (a.IsDir != b.IsDir) return a.IsDir ? -1 : 1;
            return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
        });

        _entries = list;
        SetColumns(false);
        RenderEntries();
        UpdateChrome();
    }

    private void RenderEntries()
    {
        _files.BeginUpdate();
        _files.Items.Clear();
        foreach (var e in _entries)
        {
            var item = new ListViewItem(e.Name, GetIconIndex(e.IsDir, e.Extension, e.Path)) { Tag = e };
            item.SubItems.Add(e.Modified > DateTime.MinValue ? e.Modified.ToString("yyyy-MM-dd HH:mm") : "");
            item.SubItems.Add(e.IsDir ? "文件夹" : (e.Extension.Length > 1 ? e.Extension[1..].ToUpperInvariant() : "文件"));
            item.SubItems.Add(e.IsDir ? "" : FormatSize(e.Size));
            _files.Items.Add(item);
        }
        _files.EndUpdate();
        SortListView();
        ResetListScroll();
        _statusLeft.Text = _statusLeft.Text.StartsWith("无法") ? _statusLeft.Text : $"{_entries.Count} 个项目";

        // 打开搜索结果后回到所在目录时，选中那个文件
        if (!string.IsNullOrEmpty(_pendingSelectPath))
        {
            string target = _pendingSelectPath;
            _pendingSelectPath = null;
            foreach (ListViewItem item in _files.Items)
            {
                if (item.Tag is FileEntry fe &&
                    string.Equals(fe.Path, target, StringComparison.OrdinalIgnoreCase))
                {
                    item.Selected = true;
                    item.Focused = true;
                    item.EnsureVisible();
                    break;
                }
            }
        }
    }

    private void ShowFavorites()
    {
        _favoritesView = true;
        CancelSearch();
        _searchMode = false;
        _searchEntries.Clear();
        ClearSearchInput();
        RefreshTabList();
        RenderFavorites();
        UpdateChrome();
    }

    private void RenderFavorites()
    {
        SetColumns(true);
        _files.BeginUpdate();
        _files.Items.Clear();
        foreach (var f in _favorites)
        {
            var item = new ListViewItem(f.Name, GetIconIndex(f.IsDir, f.Extension, f.Path)) { Tag = f };
            item.SubItems.Add(DateTimeOffset.FromUnixTimeMilliseconds(f.AddedAt).LocalDateTime.ToString("yyyy-MM-dd HH:mm"));
            item.SubItems.Add(f.IsDir ? "文件夹" : (f.Extension.Length > 1 ? f.Extension[1..].ToUpperInvariant() : "文件"));
            item.SubItems.Add(f.Path);
            _files.Items.Add(item);
        }
        _files.EndUpdate();
        SortListView();
        ResetListScroll();
        _statusLeft.Text = $"{_favorites.Count} 个收藏";
    }

    private void UpdateChrome()
    {
        _pathBox.Text = _favoritesView ? "收藏夹"
            : IsThisPc(_activeTab?.Path) ? "此电脑"
            : (_activeTab?.Path ?? "");
        _backButton.Enabled = _activeTab != null && _activeTab.Index > 0;
        _forwardButton.Enabled = _activeTab != null && _activeTab.Index < _activeTab.History.Count - 1;
        string trimmed = _activeTab?.Path?.TrimEnd('\\') ?? "";
        _upButton.Enabled = !_favoritesView && _activeTab != null && !IsThisPc(trimmed);

        _breadcrumb.Items.Clear();
        AddLocationButton();

        if (_favoritesView)
        {
            _breadcrumb.Items.Add(new ToolStripLabel("›") { ForeColor = Color.FromArgb(184, 192, 204) });
            _breadcrumb.Items.Add(new ToolStripLabel("收藏夹")
            {
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Color.FromArgb(31, 41, 55)
            });
        }
        else if (IsThisPc(_activeTab?.Path))
        {
            AddCrumb("此电脑", ThisPcPath, true);
        }
        else if (_activeTab != null)
        {
            string p = _activeTab.Path.Replace('/', '\\').TrimEnd('\\');
            // 保留盘符根目录的反斜杠，避免把 D:\ 规范化成 D:。
            if (p.Length == 2 && p[1] == ':') p += "\\";
            string root = Path.GetPathRoot(p);
            if (!string.IsNullOrEmpty(root))
            {
                string rest = p[root.Length..].Trim('\\');
                // 盘符始终作为地址栏第一级显示，并带上卷标，例如 本地磁盘 (D:) › Game。
                AddCrumb(GetDriveDisplayName(root), root, rest.Length == 0);
                if (rest.Length > 0)
                {
                    string current = root;
                    foreach (string seg in rest.Split('\\', StringSplitOptions.RemoveEmptyEntries))
                    {
                        current = Path.Combine(current, seg);
                        string label = seg.Equals("Users", StringComparison.OrdinalIgnoreCase) ? "用户" : seg;
                        AddCrumb(label, current, current == p);
                    }
                }
            }
            else
            {
                AddCrumb(p, p, true);
            }
        }
        HidePathEditor();
        UpdateSelectionStatus();
    }

    private void AddLocationButton()
    {
        var btn = new ToolStripSplitButton
        {
            Image = GetThisPcIconSafe(),
            DisplayStyle = ToolStripItemDisplayStyle.Image,
            ToolTipText = "位置：选择驱动器或常用文件夹",
            DropDownDirection = ToolStripDropDownDirection.BelowLeft
        };
        btn.DropDownOpening += (_, _) => FillLocationMenu(btn.DropDownItems);
        _breadcrumb.Items.Add(btn);
    }

    /// <summary>
    /// 取「此电脑」图标，设计时降级为自绘图标。
    ///
    /// 载入系统图标要走 GDI+（位图创建 + 绘制）。设计器在
    /// OnVisibleChanged 阶段首次绘制时若 GDI+ 环境异常，会直接抛
    /// "A generic error occurred in GDI+"，整个设计表面都打不开。
    /// 设计时布局并不需要真实系统图标，用自绘的同款图标即可。
    /// </summary>
    private static Bitmap GetThisPcIconSafe()
    {
        if (!IsDesignTime) return SystemIcons.GetThisPcIcon(16);
        try
        {
            return SystemIcons.GetThisPcIcon(16);
        }
        catch
        {
            // 设计器宿主里 GDI+ 不可用时退回自绘图标，绝不因图标加载失败而中断设计
            return IconPainter.CreateFolderBitmap(16);
        }
    }

    private void AddCrumb(string text, string path, bool current)
    {
        var btn = new ToolStripSplitButton
        {
            Text = text,
            Font = new Font(Font, current ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = current ? Color.FromArgb(31, 41, 55) : Accent,
            ToolTipText = path,
            DropDownDirection = ToolStripDropDownDirection.BelowLeft
        };
        btn.ButtonClick += (_, _) => BeginInvoke(new Action(() => Navigate(path)));
        // 当前目录的下拉列出它的下一级文件夹；上级路径仍列出同级文件夹，便于横向跳转。
        btn.DropDownOpening += (_, _) =>
        {
            if (current && !IsThisPc(path)) FillChildMenu(btn.DropDownItems, path);
            else FillSiblingMenu(btn.DropDownItems, path);
        };
        _breadcrumb.Items.Add(new ToolStripLabel("›") { ForeColor = Color.FromArgb(184, 192, 204) });
        _breadcrumb.Items.Add(btn);
    }

    private void FillLocationMenu(ToolStripItemCollection items)
    {
        items.Clear();
        items.Add(new ToolStripLabel("此电脑") { Font = new Font(Font, FontStyle.Bold), ForeColor = Muted });
        var pcItem = new ToolStripMenuItem("此电脑", GetThisPcIconSafe(),
            (_, _) => BeginInvoke(new Action(() => Navigate(ThisPcPath))));
        if (IsThisPc(_activeTab?.Path)) { pcItem.Checked = true; pcItem.Font = new Font(Font, FontStyle.Bold); }
        items.Add(pcItem);
        foreach (string drive in Directory.GetLogicalDrives())
            AddMenuLocation(items, drive, GetDriveDisplayName(drive));

        items.Add(new ToolStripSeparator());
        items.Add(new ToolStripLabel("常用文件夹") { Font = new Font(Font, FontStyle.Bold), ForeColor = Muted });
        AddSpecialFolder(items, "用户文件夹", Environment.SpecialFolder.UserProfile);
        AddSpecialFolder(items, "桌面", Environment.SpecialFolder.DesktopDirectory);
        AddSpecialFolder(items, "文档", Environment.SpecialFolder.MyDocuments);
        AddSpecialFolder(items, "图片", Environment.SpecialFolder.MyPictures);
        AddSpecialFolder(items, "音乐", Environment.SpecialFolder.MyMusic);
        AddSpecialFolder(items, "视频", Environment.SpecialFolder.MyVideos);
    }

    private void AddSpecialFolder(ToolStripItemCollection items, string name, Environment.SpecialFolder folder)
    {
        string path = Environment.GetFolderPath(folder);
        if (!string.IsNullOrEmpty(path)) AddMenuLocation(items, path, name);
    }

    private void AddMenuLocation(ToolStripItemCollection items, string path, string text)
    {
        Image icon = SystemIcons.GetPathIcon(path, 16) ?? IconPainter.CreateFolderBitmap(16);
        items.Add(new ToolStripMenuItem(text, icon,
            (_, _) => BeginInvoke(new Action(() => Navigate(path)))));
    }

    /// <summary>返回带卷标的盘符名称，例如「本地磁盘 (D:)」。</summary>
    private static string GetDriveDisplayName(string drivePath)
    {
        string drive = drivePath.TrimEnd('\\');
        if (drive.Length != 2 || drive[1] != ':') return drivePath;

        string label = "本地磁盘";
        try
        {
            var info = new DriveInfo(drivePath);
            if (!string.IsNullOrWhiteSpace(info.VolumeLabel)) label = info.VolumeLabel;
        }
        catch { /* 驱动器不可用时使用默认卷标 */ }
        return $"{label} ({drive})";
    }

    private static Image GetFolderMenuIcon(string path) =>
        SystemIcons.GetPathIcon(path, 16) ?? IconPainter.CreateFolderBitmap(16);

    /// <summary>列出当前目录直接包含的文件夹，供地址栏当前项下拉使用。</summary>
    private void FillChildMenu(ToolStripItemCollection items, string folderPath)
    {
        items.Clear();
        try
        {
            string current = folderPath.TrimEnd('\\');
            // 不能把 "D:\" 截成 "D:"：后者表示该盘的当前工作目录，而非根目录。
            if (current.Length == 2 && current[1] == ':') current += "\\";
            var directories = Directory.GetDirectories(current)
                .OrderBy(d => Path.GetFileName(d), StringComparer.CurrentCultureIgnoreCase)
                .ToArray();
            if (directories.Length == 0)
            {
                items.Add(new ToolStripLabel("当前目录下没有文件夹") { ForeColor = Muted });
                return;
            }

            foreach (string dir in directories)
            {
                string name = Path.GetFileName(dir);
                items.Add(new ToolStripMenuItem(name, GetFolderMenuIcon(dir),
                    (_, _) => BeginInvoke(new Action(() => Navigate(dir))))
                {
                    ToolTipText = dir
                });
            }
        }
        catch (Exception ex)
        {
            items.Add(new ToolStripLabel("无法读取当前目录：" + ex.Message) { ForeColor = Muted });
        }
    }

    private void FillSiblingMenu(ToolStripItemCollection items, string folderPath)
    {
        items.Clear();
        string trimmed = folderPath.TrimEnd('\\');

        if (IsThisPc(trimmed))
        {
            items.Add(new ToolStripLabel("此电脑") { Font = new Font(Font, FontStyle.Bold), ForeColor = Muted });
            foreach (string drive in Directory.GetLogicalDrives())
                items.Add(new ToolStripMenuItem(GetDriveDisplayName(drive), GetFolderMenuIcon(drive),
                    (_, _) => BeginInvoke(new Action(() => Navigate(drive)))));
            return;
        }

        // 驱动器根目录：下拉列出所有盘符
        if (trimmed.Length == 2 && trimmed[1] == ':')
        {
            items.Add(new ToolStripLabel("此电脑") { Font = new Font(Font, FontStyle.Bold), ForeColor = Muted });
            foreach (string drive in Directory.GetLogicalDrives())
            {
                var item = new ToolStripMenuItem(GetDriveDisplayName(drive), GetFolderMenuIcon(drive),
                    (_, _) => BeginInvoke(new Action(() => Navigate(drive))));
                if (string.Equals(drive.TrimEnd('\\'), trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    item.Checked = true;
                    item.Font = new Font(Font, FontStyle.Bold);
                }
                items.Add(item);
            }
            return;
        }

        try
        {
            string parent = Directory.GetParent(trimmed)?.FullName;
            if (string.IsNullOrEmpty(parent))
            {
                items.Add(new ToolStripLabel("无同级文件夹") { ForeColor = Muted });
                return;
            }
            var siblings = Directory.GetDirectories(parent)
                .OrderBy(d => Path.GetFileName(d), StringComparer.CurrentCultureIgnoreCase);
            foreach (string dir in siblings)
            {
                var item = new ToolStripMenuItem(Path.GetFileName(dir), GetFolderMenuIcon(dir),
                    (_, _) => BeginInvoke(new Action(() => Navigate(dir))));
                if (string.Equals(dir.TrimEnd('\\'), trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    item.Checked = true;
                    item.Font = new Font(Font, FontStyle.Bold);
                }
                items.Add(item);
            }
        }
        catch (Exception ex)
        {
            items.Add(new ToolStripLabel("无法读取同级文件夹：" + ex.Message) { ForeColor = Muted });
        }
    }

    private void UpdateSelectionStatus()
    {
        int count = _files.SelectedItems.Count;
        object sel = SelectedItem();
        _statusRight.Text = count > 1 ? $"已选 {count} 个项目" : sel switch
        {
            FileEntry e => "已选：" + e.Name,
            FavoriteItem f => "已选：" + f.Name,
            _ => ""
        };
        UpdateFavoriteButton();
    }

    /// <summary>
    /// 收藏按钮状态：已经收藏过的文件夹，收藏按钮显示为灰色（表示无需再次收藏）；
    /// 在收藏夹视图里，该按钮用于「取消收藏」，保持可点击的正常颜色。
    /// </summary>
    private void UpdateFavoriteButton()
    {
        if (_favoritesView)
        {
            bool has = SelectedItem() is FavoriteItem;
           // _favoriteButton.Text = has ? "取消收藏" : "收藏";
            _favoriteButton.ForeColor = has ? Color.FromArgb(55, 65, 81) : Color.FromArgb(154, 163, 178);
            NavToolTip.SetToolTip(_favoriteButton, has ? "删除选中的收藏 (Ctrl+D)" : "请先选中一个收藏项");
            return;
        }

        string target = FavoriteTargetPath();
        bool already = !string.IsNullOrEmpty(target) &&
                       _favorites.Any(f => string.Equals(f.Path, target, StringComparison.OrdinalIgnoreCase));
        //_favoriteButton.Text = already ? "已收藏" : "收藏";
        _favoriteButton.ForeColor = already ? Color.FromArgb(154, 163, 178) : Color.FromArgb(55, 65, 81);
        NavToolTip.SetToolTip(_favoriteButton, already
            ? "该文件夹已收藏，如需取消请在左侧「收藏夹」中操作"
            : "收藏当前目录或选中项 (Ctrl+D)");
    }

    /// <summary>当前收藏操作的目标路径：优先取选中的项目，否则取当前标签所在目录。</summary>
    private string FavoriteTargetPath()
    {
        string sel = SelectedPath();
        if (!string.IsNullOrEmpty(sel)) return sel;
        if (_activeTab == null || IsThisPc(_activeTab.Path)) return null;
        return _activeTab.Path;
    }

    /* ---------------- 收藏与打开 ---------------- */

    private void ToggleFavorite()
    {
        object sel = SelectedItem();

        // 收藏夹视图：点击收藏按钮等于删除选中收藏
        if (sel is FavoriteItem fav)
        {
            _favorites.Remove(fav);
            SaveState();
            RenderFavorites();
            UpdateSelectionStatus();
            _statusLeft.Text = $"已取消收藏：{fav.Name}（{_favorites.Count} 个收藏）";
            return;
        }
        if (_favoritesView)
        {
            _statusLeft.Text = "请先选中一个收藏项，或点击左侧收藏夹返回标签页";
            return;
        }
        if (_activeTab == null) return;

        string path;
        string name;
        bool dir;
        string ext;
        if (sel is FileEntry e)
        {
            path = e.Path; name = e.Name; dir = e.IsDir; ext = e.Extension;
        }
        else
        {
            if (IsThisPc(_activeTab.Path))
            {
                _statusLeft.Text = "「此电脑」不能收藏，请选中具体文件夹或文件";
                return;
            }
            path = _activeTab.Path;
            name = _activeTab.DisplayName;
            dir = true;
            ext = "";
        }

        int i = _favorites.FindIndex(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase));
        if (i >= 0)
        {
            // 已经收藏过：收藏按钮此时为灰色，不再重复添加，取消收藏请到「收藏夹」里操作
            _statusLeft.Text = $"「{name}」已收藏，如需取消请在左侧「收藏夹」中操作";
            return;
        }

        _favorites.Insert(0, new FavoriteItem { Path = path, Name = name, IsDir = dir, Extension = ext });
        _statusLeft.Text = $"已加入收藏夹：{name}（{_favorites.Count} 个收藏）";
        SaveState();
        UpdateSelectionStatus();
    }

    private object SelectedItem()
    {
        if (_files.SelectedItems.Count == 0) return null;
        return _files.SelectedItems[0].Tag;
    }

    private string SelectedPath()
    {
        return SelectedItem() switch
        {
            FileEntry e => e.Path,
            FavoriteItem f => f.Path,
            _ => null
        };
    }

    private void OpenSelected()
    {
        if (_searchMode) { OpenSearchResult(); return; }
        switch (SelectedItem())
        {
            case FileEntry e when e.IsDir:
                Navigate(e.Path);
                break;
            case FileEntry e:
                OpenExternal(e.Path);
                break;
            case FavoriteItem f when f.IsDir:
                // 收藏夹里的文件夹：按设置决定是否在新标签页打开
                if (_openFavoriteInNewTab) NewTab(f.Path);
                else Navigate(f.Path);
                break;
            case FavoriteItem f:
                OpenExternal(f.Path);
                break;
        }
    }

    private static void OpenPreview(FileEntry e)
    {
        using var form = new PreviewForm(e.Path, e.Name);
        form.ShowDialog();
    }

    private static void OpenInSystemExplorer(string path)
    {
        if (!Directory.Exists(path)) return;
        try
        {
            System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{path}\"")
                {
                    UseShellExecute = false
                });
        }
        catch (Exception ex)
        {
            MessageBox.Show("打开资源管理器失败：" + ex.Message, "资源管理器",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private static void OpenExternal(string path)
    {
        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show("打开失败：" + ex.Message, "资源管理器", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    /* ---------------- 图标与工具 ---------------- */

    private int GetIconIndex(bool isDir, string ext, string path)
    {
        // 文件夹按路径缓存，以保留各自的自定义图标；普通图标模式下文件按扩展名复用。
        // 缩略图模式文件必须按路径缓存，避免同一扩展名的图片共用第一张预览。
        string mode = _thumbnailView ? "thumb" : "icon";
        string key = isDir ? $"{mode}|dir|{path}"
            : _thumbnailView ? $"{mode}|file|{path}"
            : $"{mode}|file|{ext?.ToLowerInvariant()}";
        if (_iconCache.TryGetValue(key, out int cached)) return cached;

        Bitmap small = SystemIcons.GetPathIcon(path, 16);
        Bitmap large = SystemIcons.GetPathIcon(path, 32);
        if (small == null && large == null)
        {
            if (isDir)
            {
                small = IconPainter.CreateFolderBitmap(16);
                large = IconPainter.CreateFolderBitmap(32);
            }
            else
            {
                small = IconPainter.CreateDocumentBitmap(16);
                large = IconPainter.CreateDocumentBitmap(32);
            }
        }
        small ??= new Bitmap(large, new Size(16, 16));
        large ??= new Bitmap(small, new Size(32, 32));
        Bitmap thumbnail = _thumbnailView
            ? SystemIcons.CreateThumbnail(path, 64)
            : null;
        thumbnail ??= SystemIcons.CreateCenteredIcon(large, 64);

        try
        {
            // ImageList 的原生句柄是延迟创建的：句柄创建前 Images.Add 只保存位图引用，
            // 若随后释放位图，首次把 ImageList 绑定到控件时会批量克隆已释放的位图，
            // 抛出 GDI+ "Parameter is not valid."。因此传入独立副本交给 ImageList 持有。
            _smallIcons.Images.Add(new Bitmap(small));
            _largeIcons.Images.Add(new Bitmap(large));
            _thumbnailIcons.Images.Add(new Bitmap(thumbnail));
            int index = _smallIcons.Images.Count - 1;
            _iconCache[key] = index;
            return index;
        }
        finally
        {
            small.Dispose();
            large.Dispose();
            thumbnail.Dispose();
        }
    }

    private static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "";
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        double v = bytes;
        int i = 0;
        while (v >= 1024 && i < units.Length - 1) { v /= 1024; i++; }
        return (i == 0 ? v.ToString("0") : v.ToString("0.0")) + " " + units[i];
    }

    /* ---------------- 快捷键 ---------------- */

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys code = keyData & Keys.KeyCode;
        bool ctrl = (keyData & Keys.Control) != 0;
        bool alt = (keyData & Keys.Alt) != 0;
        bool shift = (keyData & Keys.Shift) != 0;
        bool editingText = _pathBox.Focused || _searchBox.Focused;

        // 文本框里的 Ctrl+C / Ctrl+V / Delete 保留给文本编辑；其余情况由文件列表处理。
        if (!editingText && !shift)
        {
            if (ctrl && code == Keys.C) { CopySelected(); return true; }
            if (ctrl && code == Keys.V) { PasteFiles(); return true; }
            if (!ctrl && !alt && code == Keys.Delete) { DeleteSelected(); return true; }
            if (!ctrl && !alt && code == Keys.F2) { RenameSelected(); return true; }
        }

        if (ctrl && code == Keys.N) { NewTab(); return true; }
        if (ctrl && code == Keys.W) { if (!_favoritesView && _activeTab != null) CloseTab(_activeTab.Id); return true; }
        if (ctrl && code == Keys.Tab)
        {
            if (_tabs.Count > 0)
            {
                int i = _tabs.FindIndex(t => t.Id == _activeTab?.Id);
                int d = (keyData & Keys.Shift) != 0 ? -1 : 1;
                SelectTab(_tabs[(i + d + _tabs.Count) % _tabs.Count].Id);
            }
            return true;
        }
        if (ctrl && code == Keys.L) { ShowPathEditor(); return true; }
        if (ctrl && code == Keys.F) { FocusSearchBox(); return true; }
        if (ctrl && code == Keys.D) { ToggleFavorite(); return true; }
        if (ctrl && code == CommaKey) { ShowSettings(); return true; }
        if (alt && code == Keys.Left) { GoHistory(-1); return true; }
        if (alt && code == Keys.Right) { GoHistory(1); return true; }
        if (code == Keys.F5)
        {
            if (_searchMode) StartSearch();
            else if (_favoritesView) RenderFavorites();
            else LoadDirectory();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <summary>把焦点移到搜索框（Ctrl+F）。</summary>
    private void FocusSearchBox()
    {
        try
        {
            _searchBox.Focus();
            _searchBox.SelectAll();
        }
        catch { /* 忽略 */ }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        SaveState();
        base.OnFormClosing(e);
    }

    /// <summary>按列表项绑定的 FileEntry / FavoriteItem 字段排序。</summary>
    private sealed class ListViewEntryComparer : System.Collections.IComparer
    {
        private readonly string _column;
        private readonly bool _ascending;

        public ListViewEntryComparer(string column, bool ascending)
        {
            _column = column;
            _ascending = ascending;
        }

        public int Compare(object x, object y)
        {
            if (x is not ListViewItem a || y is not ListViewItem b) return 0;
            object ta = a.Tag, tb = b.Tag;
            bool dirA = ta is FileEntry ea && ea.IsDir || ta is FavoriteItem fa && fa.IsDir;
            bool dirB = tb is FileEntry eb && eb.IsDir || tb is FavoriteItem fb && fb.IsDir;
            if (dirA != dirB) return dirA ? -1 : 1;

            int result = _column switch
            {
                "修改日期" or "收藏时间" => Comparer<DateTime>.Default.Compare(GetDate(ta), GetDate(tb)),
                "类型" => StringComparer.CurrentCultureIgnoreCase.Compare(GetTypeText(ta), GetTypeText(tb)),
                "大小" => Comparer<long>.Default.Compare(GetSize(ta), GetSize(tb)),
                "位置" => StringComparer.CurrentCultureIgnoreCase.Compare(GetLocation(ta), GetLocation(tb)),
                "路径" => StringComparer.CurrentCultureIgnoreCase.Compare(GetPath(ta), GetPath(tb)),
                _ => StringComparer.CurrentCultureIgnoreCase.Compare(GetName(ta), GetName(tb))
            };
            if (result == 0)
                result = StringComparer.CurrentCultureIgnoreCase.Compare(GetName(ta), GetName(tb));
            return _ascending ? result : -result;
        }

        private static string GetName(object o) => o switch
        {
            FileEntry e => e.Name ?? "",
            FavoriteItem f => f.Name ?? "",
            _ => ""
        };

        private static string GetPath(object o) => o switch
        {
            FileEntry e => e.Path ?? "",
            FavoriteItem f => f.Path ?? "",
            _ => ""
        };

        private static DateTime GetDate(object o) => o switch
        {
            FileEntry e => e.Modified,
            FavoriteItem f => DateTimeOffset.FromUnixTimeMilliseconds(f.AddedAt).LocalDateTime,
            _ => DateTime.MinValue
        };

        private static string GetTypeText(object o) => o switch
        {
            FileEntry e => e.IsDir ? "文件夹" : (e.Extension.Length > 1 ? e.Extension[1..].ToUpperInvariant() : "文件"),
            FavoriteItem f => f.IsDir ? "文件夹" : (f.Extension.Length > 1 ? f.Extension[1..].ToUpperInvariant() : "文件"),
            _ => ""
        };

        private static long GetSize(object o)
        {
            if (o is FileEntry e) return e.IsDir ? 0 : e.Size;
            if (o is FavoriteItem f && !f.IsDir && File.Exists(f.Path))
            {
                try { return new FileInfo(f.Path).Length; }
                catch { /* 文件不可访问时按 0 处理 */ }
            }
            return 0;
        }

        private static string GetLocation(object o) => o is FileEntry e ? e.Location ?? "" : "";
    }
}
