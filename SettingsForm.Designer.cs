namespace ZiyuanFileExplorer
{
    partial class SettingsForm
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
            this._contentPanel = new System.Windows.Forms.Panel();
            this._groupLabel = new System.Windows.Forms.Label();
            this._chkFavoriteNewTab = new System.Windows.Forms.CheckBox();
            this._chkTabAutoWidth = new System.Windows.Forms.CheckBox();
            this._chkActiveTabOnTop = new System.Windows.Forms.CheckBox();
            this._hintLabel = new System.Windows.Forms.Label();
            this._buttons = new System.Windows.Forms.FlowLayoutPanel();
            this._okButton = new System.Windows.Forms.Button();
            this._cancelButton = new System.Windows.Forms.Button();
            this._contentPanel.SuspendLayout();
            this._buttons.SuspendLayout();
            this.SuspendLayout();
            //
            // _contentPanel
            //
            this._contentPanel.BackColor = System.Drawing.Color.White;
            this._contentPanel.Controls.Add(this._groupLabel);
            this._contentPanel.Controls.Add(this._chkFavoriteNewTab);
            this._contentPanel.Controls.Add(this._chkTabAutoWidth);
            this._contentPanel.Controls.Add(this._chkActiveTabOnTop);
            this._contentPanel.Controls.Add(this._hintLabel);
            this._contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contentPanel.Location = new System.Drawing.Point(0, 0);
            this._contentPanel.Name = "_contentPanel";
            this._contentPanel.Size = new System.Drawing.Size(492, 214);
            this._contentPanel.TabIndex = 0;
            //
            // _groupLabel
            //
            this._groupLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._groupLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(31)))), ((int)(((byte)(41)))), ((int)(((byte)(55)))));
            this._groupLabel.Location = new System.Drawing.Point(20, 16);
            this._groupLabel.Name = "_groupLabel";
            this._groupLabel.Size = new System.Drawing.Size(120, 24);
            this._groupLabel.TabIndex = 0;
            this._groupLabel.Text = "常规";
            //
            // _chkFavoriteNewTab
            //
            this._chkFavoriteNewTab.AutoSize = true;
            this._chkFavoriteNewTab.Location = new System.Drawing.Point(24, 50);
            this._chkFavoriteNewTab.MaximumSize = new System.Drawing.Size(440, 0);
            this._chkFavoriteNewTab.Name = "_chkFavoriteNewTab";
            this._chkFavoriteNewTab.Size = new System.Drawing.Size(344, 22);
            this._chkFavoriteNewTab.TabIndex = 1;
            this._chkFavoriteNewTab.Text = "双击打开收藏夹里的文件夹时，在新的标签页上打开文件夹";
            this._chkFavoriteNewTab.UseVisualStyleBackColor = true;
            //
            // _chkTabAutoWidth
            //
            this._chkTabAutoWidth.AutoSize = true;
            this._chkTabAutoWidth.Location = new System.Drawing.Point(24, 86);
            this._chkTabAutoWidth.MaximumSize = new System.Drawing.Size(440, 0);
            this._chkTabAutoWidth.Name = "_chkTabAutoWidth";
            this._chkTabAutoWidth.Size = new System.Drawing.Size(332, 22);
            this._chkTabAutoWidth.TabIndex = 2;
            this._chkTabAutoWidth.Text = "双击标签页空白处，让标签页宽度按最长的文件名自适应";
            this._chkTabAutoWidth.UseVisualStyleBackColor = true;
            //
            // _chkActiveTabOnTop
            //
            this._chkActiveTabOnTop.AutoSize = true;
            this._chkActiveTabOnTop.Location = new System.Drawing.Point(24, 122);
            this._chkActiveTabOnTop.MaximumSize = new System.Drawing.Size(440, 0);
            this._chkActiveTabOnTop.Name = "_chkActiveTabOnTop";
            this._chkActiveTabOnTop.Size = new System.Drawing.Size(320, 22);
            this._chkActiveTabOnTop.TabIndex = 3;
            this._chkActiveTabOnTop.Text = "当前打开的文件夹标签总是显示在标签栏最上面";
            this._chkActiveTabOnTop.UseVisualStyleBackColor = true;
            //
            // _hintLabel
            //
            this._hintLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(114)))), ((int)(((byte)(128)))));
            this._hintLabel.Location = new System.Drawing.Point(24, 154);
            this._hintLabel.Name = "_hintLabel";
            this._hintLabel.Size = new System.Drawing.Size(444, 52);
            this._hintLabel.TabIndex = 4;
            this._hintLabel.Text = "提示：勾选「当前标签置顶」后，正在浏览的标签会始终排在标签栏最上方，切换标签时自动跟随；取消勾选即恢复原有顺序。在标签栏空白处双击可让标签宽度按最长名称自适应，再次双击恢复为铺满侧栏。";
            //
            // _buttons
            //
            this._buttons.Controls.Add(this._okButton);
            this._buttons.Controls.Add(this._cancelButton);
            this._buttons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._buttons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this._buttons.Location = new System.Drawing.Point(0, 214);
            this._buttons.Name = "_buttons";
            this._buttons.Padding = new System.Windows.Forms.Padding(0, 6, 12, 0);
            this._buttons.Size = new System.Drawing.Size(492, 40);
            this._buttons.TabIndex = 1;
            //
            // _okButton
            //
            this._okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this._okButton.Location = new System.Drawing.Point(395, 9);
            this._okButton.Name = "_okButton";
            this._okButton.Size = new System.Drawing.Size(85, 28);
            this._okButton.TabIndex = 0;
            this._okButton.Text = "确定";
            this._okButton.UseVisualStyleBackColor = true;
            //
            // _cancelButton
            //
            this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._cancelButton.Location = new System.Drawing.Point(304, 9);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(85, 28);
            this._cancelButton.TabIndex = 1;
            this._cancelButton.Text = "取消";
            this._cancelButton.UseVisualStyleBackColor = true;
            //
            // SettingsForm
            //
            this.AcceptButton = this._okButton;
            this.CancelButton = this._cancelButton;
            this.ClientSize = new System.Drawing.Size(492, 254);
            this.Controls.Add(this._contentPanel);
            this.Controls.Add(this._buttons);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.Icon = global::ZiyuanFileExplorer.Properties.Resources.app_icon2;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "SettingsForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "设置";
            this._contentPanel.ResumeLayout(false);
            this._contentPanel.PerformLayout();
            this._buttons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel _contentPanel;
        private System.Windows.Forms.Label _groupLabel;
        private System.Windows.Forms.CheckBox _chkFavoriteNewTab;
        private System.Windows.Forms.CheckBox _chkTabAutoWidth;
        private System.Windows.Forms.CheckBox _chkActiveTabOnTop;
        private System.Windows.Forms.Label _hintLabel;
        private System.Windows.Forms.FlowLayoutPanel _buttons;
        private System.Windows.Forms.Button _okButton;
        private System.Windows.Forms.Button _cancelButton;
    }
}
