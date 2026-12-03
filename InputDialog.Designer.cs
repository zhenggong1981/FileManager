namespace ZiyuanFileExplorer
{
    partial class InputDialog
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
            this._box = new System.Windows.Forms.TextBox();
            this._buttons = new System.Windows.Forms.FlowLayoutPanel();
            this._okButton = new System.Windows.Forms.Button();
            this._cancelButton = new System.Windows.Forms.Button();
            this._contentPanel.SuspendLayout();
            this._buttons.SuspendLayout();
            this.SuspendLayout();
            // 
            // _contentPanel
            // 
            this._contentPanel.Controls.Add(this._box);
            this._contentPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._contentPanel.Location = new System.Drawing.Point(0, 0);
            this._contentPanel.Name = "_contentPanel";
            this._contentPanel.Padding = new System.Windows.Forms.Padding(12, 14, 12, 0);
            this._contentPanel.Size = new System.Drawing.Size(404, 60);
            this._contentPanel.TabIndex = 0;
            // 
            // _box
            // 
            this._box.Dock = System.Windows.Forms.DockStyle.Top;
            this._box.Location = new System.Drawing.Point(12, 14);
            this._box.Name = "_box";
            this._box.Size = new System.Drawing.Size(380, 23);
            this._box.TabIndex = 0;
            // 
            // _buttons
            // 
            this._buttons.Controls.Add(this._okButton);
            this._buttons.Controls.Add(this._cancelButton);
            this._buttons.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._buttons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            this._buttons.Location = new System.Drawing.Point(0, 60);
            this._buttons.Name = "_buttons";
            this._buttons.Padding = new System.Windows.Forms.Padding(0, 6, 12, 0);
            this._buttons.Size = new System.Drawing.Size(404, 40);
            this._buttons.TabIndex = 1;
            // 
            // _okButton
            // 
            this._okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this._okButton.Location = new System.Drawing.Point(307, 9);
            this._okButton.Name = "_okButton";
            this._okButton.Size = new System.Drawing.Size(85, 28);
            this._okButton.TabIndex = 0;
            this._okButton.Text = "确定";
            this._okButton.UseVisualStyleBackColor = true;
            // 
            // _cancelButton
            // 
            this._cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this._cancelButton.Location = new System.Drawing.Point(216, 9);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(85, 28);
            this._cancelButton.TabIndex = 1;
            this._cancelButton.Text = "取消";
            this._cancelButton.UseVisualStyleBackColor = true;
            // 
            // InputDialog
            // 
            this.AcceptButton = this._okButton;
            this.CancelButton = this._cancelButton;
            this.ClientSize = new System.Drawing.Size(404, 100);
            this.Controls.Add(this._contentPanel);
            this.Controls.Add(this._buttons);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Icon = global::ZiyuanFileExplorer.Properties.Resources.app_icon2;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "InputDialog";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "输入";
            this._contentPanel.ResumeLayout(false);
            this._contentPanel.PerformLayout();
            this._buttons.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel _contentPanel;
        private System.Windows.Forms.TextBox _box;
        private System.Windows.Forms.FlowLayoutPanel _buttons;
        private System.Windows.Forms.Button _okButton;
        private System.Windows.Forms.Button _cancelButton;
    }
}
