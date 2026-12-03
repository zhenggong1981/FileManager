namespace ZiyuanFileExplorer
{
    partial class PreviewForm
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

        private void InitializeComponent()
        {
            this._headPanel = new System.Windows.Forms.Panel();
            this._titleLabel = new System.Windows.Forms.Label();
            this._openButton = new System.Windows.Forms.Button();
            this._closeButton = new System.Windows.Forms.Button();
            this._picture = new System.Windows.Forms.PictureBox();
            this._text = new System.Windows.Forms.TextBox();
            this._info = new System.Windows.Forms.Label();
            this._headPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._picture)).BeginInit();
            this.SuspendLayout();
            // 
            // _headPanel
            // 
            this._headPanel.BackColor = System.Drawing.Color.White;
            this._headPanel.Controls.Add(this._openButton);
            this._headPanel.Controls.Add(this._closeButton);
            this._headPanel.Controls.Add(this._titleLabel);
            this._headPanel.Dock = System.Windows.Forms.DockStyle.Top;
            this._headPanel.Location = new System.Drawing.Point(0, 0);
            this._headPanel.Name = "_headPanel";
            this._headPanel.Padding = new System.Windows.Forms.Padding(12, 9, 12, 9);
            this._headPanel.Size = new System.Drawing.Size(884, 48);
            this._headPanel.TabIndex = 0;
            // 
            // _titleLabel
            // 
            this._titleLabel.AutoSize = false;
            this._titleLabel.Dock = System.Windows.Forms.DockStyle.Left;
            this._titleLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._titleLabel.Location = new System.Drawing.Point(12, 9);
            this._titleLabel.Name = "_titleLabel";
            this._titleLabel.Size = new System.Drawing.Size(200, 30);
            this._titleLabel.TabIndex = 0;
            this._titleLabel.Text = "预览";
            this._titleLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _openButton
            // 
            this._openButton.AutoSize = true;
            this._openButton.Dock = System.Windows.Forms.DockStyle.Right;
            this._openButton.Location = new System.Drawing.Point(697, 9);
            this._openButton.Name = "_openButton";
            this._openButton.Size = new System.Drawing.Size(105, 30);
            this._openButton.TabIndex = 1;
            this._openButton.Text = "用系统程序打开";
            this._openButton.UseVisualStyleBackColor = true;
            // 
            // _closeButton
            // 
            this._closeButton.AutoSize = true;
            this._closeButton.Dock = System.Windows.Forms.DockStyle.Right;
            this._closeButton.Location = new System.Drawing.Point(802, 9);
            this._closeButton.Margin = new System.Windows.Forms.Padding(8, 0, 0, 0);
            this._closeButton.Name = "_closeButton";
            this._closeButton.Size = new System.Drawing.Size(70, 30);
            this._closeButton.TabIndex = 2;
            this._closeButton.Text = "关闭";
            this._closeButton.UseVisualStyleBackColor = true;
            // 
            // _picture
            // 
            this._picture.Dock = System.Windows.Forms.DockStyle.Fill;
            this._picture.Location = new System.Drawing.Point(0, 48);
            this._picture.Name = "_picture";
            this._picture.Size = new System.Drawing.Size(884, 572);
            this._picture.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this._picture.TabIndex = 1;
            this._picture.TabStop = false;
            // 
            // _text
            // 
            this._text.BackColor = System.Drawing.Color.White;
            this._text.Dock = System.Windows.Forms.DockStyle.Fill;
            this._text.Font = new System.Drawing.Font("Consolas", 10F);
            this._text.Location = new System.Drawing.Point(0, 48);
            this._text.Multiline = true;
            this._text.Name = "_text";
            this._text.ReadOnly = true;
            this._text.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this._text.Size = new System.Drawing.Size(884, 572);
            this._text.TabIndex = 2;
            this._text.WordWrap = false;
            // 
            // _info
            // 
            this._info.Dock = System.Windows.Forms.DockStyle.Fill;
            this._info.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(114)))), ((int)(((byte)(128)))));
            this._info.Location = new System.Drawing.Point(0, 48);
            this._info.Name = "_info";
            this._info.Padding = new System.Windows.Forms.Padding(24);
            this._info.Size = new System.Drawing.Size(884, 572);
            this._info.TabIndex = 3;
            // 
            // PreviewForm
            // 
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(884, 620);
            this.Controls.Add(this._picture);
            this.Controls.Add(this._text);
            this.Controls.Add(this._info);
            this.Controls.Add(this._headPanel);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Icon = global::ZiyuanFileExplorer.Properties.Resources.app_icon2;
            this.MinimumSize = new System.Drawing.Size(640, 420);
            this.Name = "PreviewForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "预览";
            this._headPanel.ResumeLayout(false);
            this._headPanel.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this._picture)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Panel _headPanel;
        private System.Windows.Forms.Label _titleLabel;
        private System.Windows.Forms.Button _openButton;
        private System.Windows.Forms.Button _closeButton;
        private System.Windows.Forms.PictureBox _picture;
        private System.Windows.Forms.TextBox _text;
        private System.Windows.Forms.Label _info;
    }
}
