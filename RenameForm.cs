using System;
using System.Drawing;
using System.Windows.Forms;

namespace ZiyuanFileExplorer;

/// <summary>文件重命名对话框；界面在 RenameForm.Designer.cs 中。</summary>
public partial class RenameForm : Form
{
    public string NewName => _nameBox.Text.Trim();

    public RenameForm() : this("")
    {
    }

    public RenameForm(string currentName)
    {
        InitializeComponent();
        _nameBox.Text = currentName;
        int extensionLength = System.IO.Path.GetExtension(currentName)?.Length ?? 0;
        _nameBox.Select(0, Math.Max(0, currentName.Length - extensionLength));
    }

    private void OkButtonClick(object sender, EventArgs e)
    {
        if (NewName.Length == 0)
        {
            MessageBox.Show(this, "名称不能为空。", "重命名", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _nameBox.Focus();
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }
}
