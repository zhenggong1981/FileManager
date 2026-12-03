namespace ZiyuanFileExplorer
{
    partial class RenameForm
    {
        private System.ComponentModel.IContainer components = null;
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            _hintLabel = new System.Windows.Forms.Label();
            _nameBox = new System.Windows.Forms.TextBox();
            _okButton = new System.Windows.Forms.Button();
            _cancelButton = new System.Windows.Forms.Button();
            SuspendLayout();
            _hintLabel.AutoSize = true;
            _hintLabel.Location = new System.Drawing.Point(12, 12);
            _hintLabel.Name = "_hintLabel";
            _hintLabel.Size = new System.Drawing.Size(260, 15);
            _hintLabel.TabIndex = 0;
            _hintLabel.Text = "请输入新的文件或文件夹名称：";
            _nameBox.Location = new System.Drawing.Point(12, 34);
            _nameBox.Name = "_nameBox";
            _nameBox.Size = new System.Drawing.Size(360, 23);
            _nameBox.TabIndex = 1;
            _okButton.Location = new System.Drawing.Point(216, 70);
            _okButton.Name = "_okButton";
            _okButton.Size = new System.Drawing.Size(75, 28);
            _okButton.TabIndex = 2;
            _okButton.Text = "确定";
            _okButton.UseVisualStyleBackColor = true;
            _okButton.Click += OkButtonClick;
            _cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            _cancelButton.Location = new System.Drawing.Point(297, 70);
            _cancelButton.Name = "_cancelButton";
            _cancelButton.Size = new System.Drawing.Size(75, 28);
            _cancelButton.TabIndex = 3;
            _cancelButton.Text = "取消";
            _cancelButton.UseVisualStyleBackColor = true;
            AcceptButton = _okButton;
            CancelButton = _cancelButton;
            AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(384, 114);
            Controls.Add(_hintLabel);
            Controls.Add(_nameBox);
            Controls.Add(_okButton);
            Controls.Add(_cancelButton);
            Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "RenameForm";
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "重命名";
            ResumeLayout(false);
            PerformLayout();
        }

        private System.Windows.Forms.Label _hintLabel;
        private System.Windows.Forms.TextBox _nameBox;
        private System.Windows.Forms.Button _okButton;
        private System.Windows.Forms.Button _cancelButton;
    }
}
