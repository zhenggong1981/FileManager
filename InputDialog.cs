using System.Windows.Forms;

namespace ZiyuanFileExplorer;

/// <summary>简单的文本输入对话框（界面在 InputDialog.Designer.cs 中，可在设计器里调整）。</summary>
public partial class InputDialog : Form
{
    public string Value => _box.Text;

    /// <summary>供 Visual Studio 设计器实例化使用。</summary>
    public InputDialog() : this("输入", string.Empty)
    {
    }

    public InputDialog(string title, string initial)
    {
        InitializeComponent();
        Text = title;
        _box.Text = initial ?? string.Empty;
        _box.SelectAll();
    }
}
