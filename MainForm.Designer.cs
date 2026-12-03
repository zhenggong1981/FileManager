namespace ZiyuanFileExplorer
{
    partial class MainForm
    {
        /// <summary>设计器所需变量。</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>清理正在使用的资源。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            _split = new SplitContainer();
            _sidebar = new TableLayoutPanel();
            _brandPanel = new Panel();
            _brandLabel = new Label();
            _brandLogo = new PictureBox();
            _fixedLabel = new Label();
            _favoritesButton = new Button();
            _tabsLabel = new Label();
            _tabList = new TabListBox();
            _newTabButton = new Button();
            _footLabel = new Label();
            _settingsButton = new Button();
            _files = new ListView();
            _searchBar = new TableLayoutPanel();
            _searchLabel = new Label();
            _searchBox = new TextBox();
            _searchRecursive = new CheckBox();
            _toolbar = new TableLayoutPanel();
            _navPanel = new FlowLayoutPanel();
            _backButton = new Button();
            _forwardButton = new Button();
            _upButton = new Button();
            _refreshButton = new Button();
            _pathLabel = new Label();
            _pathCell = new TableLayoutPanel();
            _breadcrumbHost = new Panel();
            _breadcrumb = new ToolStrip();
            _pathBox = new TextBox();
            _goButton = new Button();
            _favoriteButton = new Button();
            _status = new StatusStrip();
            _statusLeft = new ToolStripStatusLabel();
            _statusRight = new ToolStripStatusLabel();
            _viewButton = new ToolStripButton();
            ((System.ComponentModel.ISupportInitialize)_split).BeginInit();
            _split.Panel1.SuspendLayout();
            _split.Panel2.SuspendLayout();
            _split.SuspendLayout();
            _sidebar.SuspendLayout();
            _brandPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)_brandLogo).BeginInit();
            _searchBar.SuspendLayout();
            _toolbar.SuspendLayout();
            _navPanel.SuspendLayout();
            _pathCell.SuspendLayout();
            _breadcrumbHost.SuspendLayout();
            _status.SuspendLayout();
            SuspendLayout();
            // 
            // _split
            // 
            _split.BackColor = SystemColors.Control;
            _split.Dock = DockStyle.Fill;
            _split.FixedPanel = FixedPanel.Panel1;
            _split.Location = new Point(0, 0);
            _split.Name = "_split";
            // 
            // _split.Panel1
            // 
            _split.Panel1.Controls.Add(_sidebar);
            // 
            // _split.Panel2
            // 
            _split.Panel2.Controls.Add(_files);
            _split.Panel2.Controls.Add(_searchBar);
            _split.Panel2.Controls.Add(_toolbar);
            _split.Panel2.Controls.Add(_status);
            _split.Size = new Size(1352, 781);
            _split.SplitterDistance = 224;
            _split.SplitterWidth = 5;
            _split.TabIndex = 0;
            // 
            // _sidebar
            // 
            _sidebar.BackColor = Color.FromArgb(244, 246, 250);
            _sidebar.ColumnCount = 1;
            _sidebar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _sidebar.Controls.Add(_brandPanel, 0, 0);
            _sidebar.Controls.Add(_fixedLabel, 0, 1);
            _sidebar.Controls.Add(_favoritesButton, 0, 2);
            _sidebar.Controls.Add(_tabsLabel, 0, 3);
            _sidebar.Controls.Add(_tabList, 0, 4);
            _sidebar.Controls.Add(_newTabButton, 0, 5);
            _sidebar.Controls.Add(_footLabel, 0, 6);
            _sidebar.Controls.Add(_settingsButton, 0, 7);
            _sidebar.Dock = DockStyle.Fill;
            _sidebar.Location = new Point(0, 0);
            _sidebar.Margin = new Padding(0);
            _sidebar.Name = "_sidebar";
            _sidebar.RowCount = 8;
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            _sidebar.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            _sidebar.Size = new Size(224, 781);
            _sidebar.TabIndex = 0;
            // 
            // _brandPanel
            // 
            _brandPanel.BackColor = Color.White;
            _brandPanel.Controls.Add(_brandLabel);
            _brandPanel.Controls.Add(_brandLogo);
            _brandPanel.Dock = DockStyle.Fill;
            _brandPanel.Location = new Point(0, 0);
            _brandPanel.Margin = new Padding(0);
            _brandPanel.Name = "_brandPanel";
            _brandPanel.Size = new Size(224, 52);
            _brandPanel.TabIndex = 0;
            // 
            // _brandLabel
            // 
            _brandLabel.BackColor = Color.White;
            _brandLabel.Dock = DockStyle.Fill;
            _brandLabel.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            _brandLabel.ForeColor = Color.FromArgb(31, 41, 55);
            _brandLabel.Location = new Point(48, 0);
            _brandLabel.Margin = new Padding(0);
            _brandLabel.Name = "_brandLabel";
            _brandLabel.Padding = new Padding(2, 0, 0, 0);
            _brandLabel.Size = new Size(176, 52);
            _brandLabel.TabIndex = 0;
            _brandLabel.Text = "资源管理器";
            _brandLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _brandLogo
            // 
            _brandLogo.BackColor = Color.Transparent;
            _brandLogo.Dock = DockStyle.Left;
            _brandLogo.Image = Properties.Resources.logo2;
            _brandLogo.Location = new Point(0, 0);
            _brandLogo.Margin = new Padding(0);
            _brandLogo.Name = "_brandLogo";
            _brandLogo.Size = new Size(48, 52);
            _brandLogo.SizeMode = PictureBoxSizeMode.Zoom;
            _brandLogo.TabIndex = 1;
            _brandLogo.TabStop = false;
            // 
            // _fixedLabel
            // 
            _fixedLabel.Dock = DockStyle.Fill;
            _fixedLabel.ForeColor = SystemColors.ActiveCaptionText;
            _fixedLabel.Location = new Point(0, 52);
            _fixedLabel.Margin = new Padding(0);
            _fixedLabel.Name = "_fixedLabel";
            _fixedLabel.Size = new Size(224, 24);
            _fixedLabel.TabIndex = 1;
            _fixedLabel.Text = "  固定";
            _fixedLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _favoritesButton
            // 
            _favoritesButton.BackColor = Color.Transparent;
            _favoritesButton.Dock = DockStyle.Fill;
            _favoritesButton.FlatAppearance.BorderSize = 0;
            _favoritesButton.FlatStyle = FlatStyle.Flat;
            _favoritesButton.ForeColor = SystemColors.ActiveCaptionText;
            _favoritesButton.Location = new Point(8, 76);
            _favoritesButton.Margin = new Padding(8, 0, 8, 0);
            _favoritesButton.Name = "_favoritesButton";
            _favoritesButton.Padding = new Padding(14, 0, 0, 0);
            _favoritesButton.Size = new Size(208, 40);
            _favoritesButton.TabIndex = 2;
            _favoritesButton.Text = "★  收藏夹";
            _favoritesButton.TextAlign = ContentAlignment.MiddleLeft;
            _favoritesButton.UseVisualStyleBackColor = false;
            // 
            // _tabsLabel
            // 
            _tabsLabel.Dock = DockStyle.Fill;
            _tabsLabel.ForeColor = SystemColors.ActiveCaptionText;
            _tabsLabel.Location = new Point(0, 116);
            _tabsLabel.Margin = new Padding(0);
            _tabsLabel.Name = "_tabsLabel";
            _tabsLabel.Size = new Size(224, 26);
            _tabsLabel.TabIndex = 3;
            _tabsLabel.Text = "  标签页";
            _tabsLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _tabList
            // 
            _tabList.BackColor = Color.FromArgb(244, 246, 250);
            _tabList.BorderStyle = BorderStyle.None;
            _tabList.Dock = DockStyle.Fill;
            _tabList.DrawMode = DrawMode.OwnerDrawFixed;
            _tabList.IntegralHeight = false;
            _tabList.ItemHeight = 44;
            _tabList.Location = new Point(8, 142);
            _tabList.Margin = new Padding(8, 0, 8, 0);
            _tabList.Name = "_tabList";
            _tabList.Size = new Size(208, 555);
            _tabList.TabIndex = 4;
            // 
            // _newTabButton
            // 
            _newTabButton.BackColor = Color.Transparent;
            _newTabButton.Dock = DockStyle.Fill;
            _newTabButton.FlatAppearance.BorderSize = 0;
            _newTabButton.FlatStyle = FlatStyle.Flat;
            _newTabButton.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            _newTabButton.ForeColor = Color.FromArgb(37, 99, 235);
            _newTabButton.Location = new Point(8, 697);
            _newTabButton.Margin = new Padding(8, 0, 8, 4);
            _newTabButton.Name = "_newTabButton";
            _newTabButton.Padding = new Padding(14, 0, 0, 0);
            _newTabButton.Size = new Size(208, 24);
            _newTabButton.TabIndex = 5;
            _newTabButton.Text = "＋  新建标签  (Ctrl+N)";
            _newTabButton.TextAlign = ContentAlignment.MiddleLeft;
            _newTabButton.UseVisualStyleBackColor = false;
            // 
            // _footLabel
            // 
            _footLabel.Dock = DockStyle.Fill;
            _footLabel.ForeColor = Color.FromArgb(154, 163, 178);
            _footLabel.Location = new Point(0, 725);
            _footLabel.Margin = new Padding(0);
            _footLabel.Name = "_footLabel";
            _footLabel.Size = new Size(224, 28);
            _footLabel.TabIndex = 6;
            _footLabel.Text = "  双击标签可重命名";
            _footLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _settingsButton
            // 
            _settingsButton.BackColor = Color.Transparent;
            _settingsButton.Dock = DockStyle.Fill;
            _settingsButton.FlatAppearance.BorderSize = 0;
            _settingsButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 248);
            _settingsButton.FlatStyle = FlatStyle.Flat;
            _settingsButton.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            _settingsButton.ForeColor = Color.FromArgb(71, 85, 105);
            _settingsButton.Location = new Point(8, 753);
            _settingsButton.Margin = new Padding(8, 0, 8, 0);
            _settingsButton.Name = "_settingsButton";
            _settingsButton.Size = new Size(208, 28);
            _settingsButton.TabIndex = 7;
            _settingsButton.Text = "⚙ 设置";
            _settingsButton.TextAlign = ContentAlignment.MiddleLeft;
            _settingsButton.UseVisualStyleBackColor = false;
            // 
            // _files
            // 
            _files.Alignment = ListViewAlignment.Default;
            _files.AutoArrange = false;
            _files.BackColor = Color.White;
            _files.BorderStyle = BorderStyle.None;
            _files.Dock = DockStyle.Fill;
            _files.FullRowSelect = true;
            _files.Location = new Point(0, 88);
            _files.MultiSelect = false;
            _files.Name = "_files";
            _files.Size = new Size(1123, 671);
            _files.TabIndex = 2;
            _files.UseCompatibleStateImageBehavior = false;
            _files.View = View.Details;
            // 
            // _searchBar
            // 
            _searchBar.ColumnCount = 3;
            _searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 64F));
            _searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _searchBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96F));
            _searchBar.Controls.Add(_searchLabel, 0, 0);
            _searchBar.Controls.Add(_searchBox, 1, 0);
            _searchBar.Controls.Add(_searchRecursive, 2, 0);
            _searchBar.Dock = DockStyle.Top;
            _searchBar.Location = new Point(0, 48);
            _searchBar.Margin = new Padding(0);
            _searchBar.Name = "_searchBar";
            _searchBar.Padding = new Padding(12, 4, 12, 6);
            _searchBar.RowCount = 1;
            _searchBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            _searchBar.Size = new Size(1123, 40);
            _searchBar.TabIndex = 1;
            // 
            // _searchLabel
            // 
            _searchLabel.Dock = DockStyle.Fill;
            _searchLabel.ForeColor = Color.FromArgb(71, 85, 105);
            _searchLabel.Location = new Point(12, 4);
            _searchLabel.Margin = new Padding(0);
            _searchLabel.Name = "_searchLabel";
            _searchLabel.Size = new Size(64, 30);
            _searchLabel.TabIndex = 0;
            _searchLabel.Text = "🔍 搜索";
            _searchLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _searchBox
            // 
            _searchBox.Dock = DockStyle.Fill;
            _searchBox.Font = new Font("Microsoft YaHei UI", 9F);
            _searchBox.Location = new Point(76, 4);
            _searchBox.Margin = new Padding(0, 0, 8, 0);
            _searchBox.Name = "_searchBox";
            _searchBox.Size = new Size(931, 23);
            _searchBox.TabIndex = 1;
            // 
            // _searchRecursive
            // 
            _searchRecursive.Checked = true;
            _searchRecursive.CheckState = CheckState.Checked;
            _searchRecursive.Dock = DockStyle.Fill;
            _searchRecursive.ForeColor = Color.FromArgb(71, 85, 105);
            _searchRecursive.Location = new Point(1015, 4);
            _searchRecursive.Margin = new Padding(0);
            _searchRecursive.Name = "_searchRecursive";
            _searchRecursive.Size = new Size(96, 30);
            _searchRecursive.TabIndex = 2;
            _searchRecursive.Text = "包含子目录";
            // 
            // _toolbar
            // 
            _toolbar.ColumnCount = 4;
            _toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 146F));
            _toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            _toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55F));
            _toolbar.Controls.Add(_navPanel, 0, 0);
            _toolbar.Controls.Add(_pathLabel, 1, 0);
            _toolbar.Controls.Add(_pathCell, 2, 0);
            _toolbar.Controls.Add(_favoriteButton, 3, 0);
            _toolbar.Dock = DockStyle.Top;
            _toolbar.Location = new Point(0, 0);
            _toolbar.Margin = new Padding(0);
            _toolbar.Name = "_toolbar";
            _toolbar.Padding = new Padding(12, 8, 12, 8);
            _toolbar.RowCount = 1;
            _toolbar.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            _toolbar.Size = new Size(1123, 48);
            _toolbar.TabIndex = 1;
            // 
            // _navPanel
            // 
            _navPanel.Controls.Add(_backButton);
            _navPanel.Controls.Add(_forwardButton);
            _navPanel.Controls.Add(_upButton);
            _navPanel.Controls.Add(_refreshButton);
            _navPanel.Dock = DockStyle.Fill;
            _navPanel.Location = new Point(12, 8);
            _navPanel.Margin = new Padding(0);
            _navPanel.Name = "_navPanel";
            _navPanel.Size = new Size(146, 32);
            _navPanel.TabIndex = 0;
            _navPanel.WrapContents = false;
            // 
            // _backButton
            // 
            _backButton.FlatAppearance.BorderSize = 0;
            _backButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 248);
            _backButton.FlatStyle = FlatStyle.Flat;
            _backButton.Font = new Font("Segoe UI Symbol", 13F);
            _backButton.ForeColor = Color.FromArgb(71, 85, 105);
            _backButton.Image = Properties.Resources.icon_back;
            _backButton.Location = new Point(0, 0);
            _backButton.Margin = new Padding(0, 0, 4, 0);
            _backButton.Name = "_backButton";
            _backButton.Size = new Size(32, 30);
            _backButton.TabIndex = 0;
            _backButton.UseVisualStyleBackColor = false;
            // 
            // _forwardButton
            // 
            _forwardButton.FlatAppearance.BorderSize = 0;
            _forwardButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 248);
            _forwardButton.FlatStyle = FlatStyle.Flat;
            _forwardButton.Font = new Font("Segoe UI Symbol", 13F);
            _forwardButton.ForeColor = Color.FromArgb(71, 85, 105);
            _forwardButton.Image = Properties.Resources.icon_forward;
            _forwardButton.Location = new Point(36, 0);
            _forwardButton.Margin = new Padding(0, 0, 4, 0);
            _forwardButton.Name = "_forwardButton";
            _forwardButton.Size = new Size(32, 30);
            _forwardButton.TabIndex = 1;
            _forwardButton.UseVisualStyleBackColor = false;
            // 
            // _upButton
            // 
            _upButton.FlatAppearance.BorderSize = 0;
            _upButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 248);
            _upButton.FlatStyle = FlatStyle.Flat;
            _upButton.Font = new Font("Segoe UI Symbol", 13F);
            _upButton.ForeColor = Color.FromArgb(71, 85, 105);
            _upButton.Image = Properties.Resources.icon_prev_error;
            _upButton.Location = new Point(72, 0);
            _upButton.Margin = new Padding(0, 0, 4, 0);
            _upButton.Name = "_upButton";
            _upButton.Size = new Size(32, 30);
            _upButton.TabIndex = 2;
            _upButton.UseVisualStyleBackColor = false;
            // 
            // _refreshButton
            // 
            _refreshButton.FlatAppearance.BorderSize = 0;
            _refreshButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 242, 248);
            _refreshButton.FlatStyle = FlatStyle.Flat;
            _refreshButton.Font = new Font("Segoe UI Symbol", 13F);
            _refreshButton.ForeColor = Color.FromArgb(71, 85, 105);
            _refreshButton.Image = Properties.Resources.icon_refresh_view_contents;
            _refreshButton.Location = new Point(108, 0);
            _refreshButton.Margin = new Padding(0, 0, 4, 0);
            _refreshButton.Name = "_refreshButton";
            _refreshButton.Size = new Size(32, 30);
            _refreshButton.TabIndex = 3;
            _refreshButton.UseVisualStyleBackColor = false;
            // 
            // _pathLabel
            // 
            _pathLabel.Dock = DockStyle.Fill;
            _pathLabel.ForeColor = SystemColors.ActiveCaptionText;
            _pathLabel.Location = new Point(158, 8);
            _pathLabel.Margin = new Padding(0);
            _pathLabel.Name = "_pathLabel";
            _pathLabel.Size = new Size(42, 32);
            _pathLabel.TabIndex = 1;
            _pathLabel.Text = "路径";
            _pathLabel.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _pathCell
            // 
            _pathCell.ColumnCount = 2;
            _pathCell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            _pathCell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 66F));
            _pathCell.Controls.Add(_breadcrumbHost, 0, 0);
            _pathCell.Controls.Add(_goButton, 1, 0);
            _pathCell.Dock = DockStyle.Fill;
            _pathCell.Location = new Point(200, 8);
            _pathCell.Margin = new Padding(0);
            _pathCell.Name = "_pathCell";
            _pathCell.RowCount = 1;
            _pathCell.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            _pathCell.Size = new Size(856, 32);
            _pathCell.TabIndex = 2;
            // 
            // _breadcrumbHost
            // 
            _breadcrumbHost.BackColor = Color.White;
            _breadcrumbHost.Controls.Add(_breadcrumb);
            _breadcrumbHost.Controls.Add(_pathBox);
            _breadcrumbHost.Dock = DockStyle.Fill;
            _breadcrumbHost.Location = new Point(0, 0);
            _breadcrumbHost.Margin = new Padding(0);
            _breadcrumbHost.Name = "_breadcrumbHost";
            _breadcrumbHost.Size = new Size(790, 32);
            _breadcrumbHost.TabIndex = 0;
            // 
            // _breadcrumb
            // 
            _breadcrumb.AutoSize = false;
            _breadcrumb.BackColor = Color.White;
            _breadcrumb.Dock = DockStyle.Fill;
            _breadcrumb.ForeColor = Color.FromArgb(31, 41, 55);
            _breadcrumb.GripStyle = ToolStripGripStyle.Hidden;
            _breadcrumb.Location = new Point(0, 0);
            _breadcrumb.Name = "_breadcrumb";
            _breadcrumb.Padding = new Padding(6, 0, 0, 0);
            _breadcrumb.RenderMode = ToolStripRenderMode.System;
            _breadcrumb.Size = new Size(790, 32);
            _breadcrumb.TabIndex = 0;
            // 
            // _pathBox
            // 
            _pathBox.BorderStyle = BorderStyle.None;
            _pathBox.Dock = DockStyle.Fill;
            _pathBox.Font = new Font("Microsoft YaHei UI", 9F);
            _pathBox.Location = new Point(0, 0);
            _pathBox.Margin = new Padding(0);
            _pathBox.Multiline = true;
            _pathBox.Name = "_pathBox";
            _pathBox.Size = new Size(790, 32);
            _pathBox.TabIndex = 1;
            _pathBox.Visible = false;
            _pathBox.WordWrap = false;
            // 
            // _goButton
            // 
            _goButton.BackColor = SystemColors.Control;
            _goButton.FlatAppearance.BorderColor = Color.FromArgb(216, 222, 233);
            _goButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 240, 255);
            _goButton.FlatStyle = FlatStyle.Flat;
            _goButton.ForeColor = SystemColors.ActiveCaptionText;
            _goButton.Image = Properties.Resources.icon_go_arrow;
            _goButton.ImageAlign = ContentAlignment.MiddleLeft;
            _goButton.Location = new Point(798, 1);
            _goButton.Margin = new Padding(8, 1, 4, 1);
            _goButton.MinimumSize = new Size(62, 30);
            _goButton.Name = "_goButton";
            _goButton.Size = new Size(62, 30);
            _goButton.TabIndex = 1;
            _goButton.Text = "前往";
            _goButton.TextAlign = ContentAlignment.MiddleRight;
            _goButton.UseVisualStyleBackColor = false;
            // 
            // _favoriteButton
            // 
            _favoriteButton.FlatAppearance.BorderColor = Color.FromArgb(216, 222, 233);
            _favoriteButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(232, 240, 255);
            _favoriteButton.FlatStyle = FlatStyle.Flat;
            _favoriteButton.ForeColor = SystemColors.ActiveCaptionText;
            _favoriteButton.Image = Properties.Resources.RatingBar;
            _favoriteButton.ImageAlign = ContentAlignment.MiddleLeft;
            _favoriteButton.Location = new Point(1056, 9);
            _favoriteButton.Margin = new Padding(0, 1, 4, 1);
            _favoriteButton.MinimumSize = new Size(62, 30);
            _favoriteButton.Name = "_favoriteButton";
            _favoriteButton.Size = new Size(62, 30);
            _favoriteButton.TabIndex = 0;
            _favoriteButton.Text = "收藏";
            _favoriteButton.TextAlign = ContentAlignment.MiddleRight;
            _favoriteButton.UseVisualStyleBackColor = false;
            // 
            // _status
            // 
            _status.Items.AddRange(new ToolStripItem[] { _statusLeft, _statusRight, _viewButton });
            _status.Location = new Point(0, 759);
            _status.Name = "_status";
            _status.Size = new Size(1123, 22);
            _status.SizingGrip = false;
            _status.TabIndex = 0;
            // 
            // _statusLeft
            // 
            _statusLeft.Name = "_statusLeft";
            _statusLeft.Size = new Size(1051, 17);
            _statusLeft.Spring = true;
            _statusLeft.Text = "就绪";
            _statusLeft.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _statusRight
            // 
            _statusRight.ForeColor = Color.FromArgb(107, 114, 128);
            _statusRight.Name = "_statusRight";
            _statusRight.Size = new Size(0, 17);
            _statusRight.TextAlign = ContentAlignment.MiddleRight;
            // 
            // _viewButton
            // 
            _viewButton.AutoSize = false;
            _viewButton.DisplayStyle = ToolStripItemDisplayStyle.Text;
            _viewButton.ForeColor = Color.FromArgb(55, 65, 81);
            _viewButton.Margin = new Padding(8, 1, 2, 1);
            _viewButton.Name = "_viewButton";
            _viewButton.Size = new Size(44, 20);
            _viewButton.Text = "▦ 网格";
            _viewButton.ToolTipText = "在列表与网格视图之间切换";
            // 
            // MainForm
            // 
            BackColor = Color.White;
            ClientSize = new Size(1352, 781);
            Controls.Add(_split);
            Font = new Font("Microsoft YaHei UI", 9F);
            Icon = Properties.Resources.app_icon2;
            MinimumSize = new Size(900, 600);
            Name = "MainForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "资源管理器";
            _split.Panel1.ResumeLayout(false);
            _split.Panel2.ResumeLayout(false);
            _split.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)_split).EndInit();
            _split.ResumeLayout(false);
            _sidebar.ResumeLayout(false);
            _brandPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)_brandLogo).EndInit();
            _searchBar.ResumeLayout(false);
            _searchBar.PerformLayout();
            _toolbar.ResumeLayout(false);
            _navPanel.ResumeLayout(false);
            _pathCell.ResumeLayout(false);
            _breadcrumbHost.ResumeLayout(false);
            _breadcrumbHost.PerformLayout();
            _status.ResumeLayout(false);
            _status.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.SplitContainer _split;
        private System.Windows.Forms.TableLayoutPanel _sidebar;
        private System.Windows.Forms.Panel _brandPanel;
        private System.Windows.Forms.PictureBox _brandLogo;
        private System.Windows.Forms.Label _brandLabel;
        private System.Windows.Forms.Label _fixedLabel;
        private System.Windows.Forms.Button _favoritesButton;
        private System.Windows.Forms.Label _tabsLabel;
        private ZiyuanFileExplorer.TabListBox _tabList;
        private System.Windows.Forms.Button _newTabButton;
        private System.Windows.Forms.Label _footLabel;
        private System.Windows.Forms.TableLayoutPanel _toolbar;
        private System.Windows.Forms.FlowLayoutPanel _navPanel;
        private System.Windows.Forms.Button _backButton;
        private System.Windows.Forms.Button _forwardButton;
        private System.Windows.Forms.Button _upButton;
        private System.Windows.Forms.Button _refreshButton;
        private System.Windows.Forms.Label _pathLabel;
        private System.Windows.Forms.TableLayoutPanel _pathCell;
        private System.Windows.Forms.Panel _breadcrumbHost;
        private System.Windows.Forms.ToolStrip _breadcrumb;
        private System.Windows.Forms.TextBox _pathBox;
        private System.Windows.Forms.Button _goButton;
        private System.Windows.Forms.Button _favoriteButton;
        private System.Windows.Forms.TableLayoutPanel _searchBar;
        private System.Windows.Forms.Label _searchLabel;
        private System.Windows.Forms.TextBox _searchBox;
        private System.Windows.Forms.CheckBox _searchRecursive;
        private System.Windows.Forms.Button _settingsButton;
        private System.Windows.Forms.ListView _files;
        private System.Windows.Forms.StatusStrip _status;
        private System.Windows.Forms.ToolStripStatusLabel _statusLeft;
        private System.Windows.Forms.ToolStripStatusLabel _statusRight;
        private System.Windows.Forms.ToolStripButton _viewButton;
    }
}
