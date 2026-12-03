using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace ZiyuanFileExplorer;

/// <summary>图片/文本预览窗口（界面在 PreviewForm.Designer.cs 中，可在设计器里调整）。</summary>
public partial class PreviewForm : Form
{
    private readonly string _path;
    private Image _image;

    /// <summary>供 Visual Studio 设计器实例化使用。</summary>
    public PreviewForm() : this(string.Empty, "预览")
    {
    }

    public PreviewForm(string path, string name)
    {
        InitializeComponent();
        _path = path;
        Text = "预览 - " + name;
        _titleLabel.Text = name;
        _titleLabel.Width = Math.Max(200, Math.Min(520, TextRenderer.MeasureText(name, Font).Width + 20));

        _openButton.Click += (_, _) => OpenExternal();
        _closeButton.Click += (_, _) => Close();
        Disposed += (_, _) => { _image?.Dispose(); _image = null; };

        if (!string.IsNullOrEmpty(path)) LoadContent(path);
    }

    private void LoadContent(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        var imageExts = new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".ico", ".tif", ".tiff" };
        if (Array.IndexOf(imageExts, ext) >= 0)
        {
            try
            {
                _image = Image.FromFile(path);
                _picture.Image = _image;
                _picture.Visible = true;
                _text.Visible = false;
                _info.Visible = false;
                return;
            }
            catch (Exception ex)
            {
                ShowInfo("图片加载失败：" + ex.Message);
                return;
            }
        }

        try
        {
            using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            string content = reader.ReadToEnd();
            if (content.Length > 2_000_000) content = content[..2_000_000] + "\n\n……（内容过长，仅显示前 200 万字符）";
            _text.Text = content;
            _text.SelectionStart = 0;
            _text.Visible = true;
            _picture.Visible = false;
            _info.Visible = false;
        }
        catch (Exception ex)
        {
            ShowInfo($"此类型无法文本预览：{ex.Message}\n\n路径：{path}\n类型：{(string.IsNullOrEmpty(ext) ? "文件" : ext)}");
        }
    }

    private void ShowInfo(string message)
    {
        _info.Text = message;
        _info.Visible = true;
        _picture.Visible = false;
        _text.Visible = false;
    }

    private void OpenExternal()
    {
        try
        {
            Process.Start(new ProcessStartInfo(_path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "打开失败：" + ex.Message, "资源管理器", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
