using System.Windows.Forms;

namespace ZiyuanFileExplorer;

/// <summary>
/// 设置对话框（界面在 SettingsForm.Designer.cs 中，可在设计器里调整）。
/// </summary>
public partial class SettingsForm : Form
{
    /// <summary>双击打开收藏夹里的文件夹时，是否在新标签页打开。</summary>
    public bool OpenFavoriteInNewTab => _chkFavoriteNewTab.Checked;

    /// <summary>是否允许「双击标签页空白处」触发标签宽度自适应。</summary>
    public bool TabWidthAutoFitEnabled => _chkTabAutoWidth.Checked;

    /// <summary>当前打开的文件夹标签是否总是显示在标签栏最上方。</summary>
    public bool ActiveTabOnTop => _chkActiveTabOnTop.Checked;

    /// <summary>供 Visual Studio 设计器实例化使用。</summary>
    public SettingsForm() : this(false, true, false)
    {
    }

    public SettingsForm(bool openFavoriteInNewTab, bool tabWidthAutoFitEnabled, bool activeTabOnTop)
    {
        InitializeComponent();
        _chkFavoriteNewTab.Checked = openFavoriteInNewTab;
        _chkTabAutoWidth.Checked = tabWidthAutoFitEnabled;
        _chkActiveTabOnTop.Checked = activeTabOnTop;
    }
}
