namespace KeePassagePlugin.Forms
{
    partial class KeyPromptForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.passphraseSecureTextBox = new KeePass.UI.SecureTextBoxEx();
            this.passphraseLabel = new System.Windows.Forms.Label();
            this.okButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.hidePassphraseCheckBox = new System.Windows.Forms.CheckBox();
            this.SuspendLayout();
            // 
            // passphraseSecureTextBox
            // 
            this.passphraseSecureTextBox.Location = new System.Drawing.Point(119, 6);
            this.passphraseSecureTextBox.Name = "passphraseSecureTextBox";
            this.passphraseSecureTextBox.Size = new System.Drawing.Size(634, 20);
            this.passphraseSecureTextBox.TabIndex = 1;
            // 
            // passphraseLabel
            // 
            this.passphraseLabel.AutoSize = true;
            this.passphraseLabel.Location = new System.Drawing.Point(3, 13);
            this.passphraseLabel.Name = "passphraseLabel";
            this.passphraseLabel.Size = new System.Drawing.Size(65, 13);
            this.passphraseLabel.TabIndex = 0;
            this.passphraseLabel.Text = "&Passphrase:";
            // 
            // okButton
            // 
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.Location = new System.Drawing.Point(635, 32);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(75, 23);
            this.okButton.TabIndex = 8;
            this.okButton.Text = "OK";
            this.okButton.UseVisualStyleBackColor = true;
            this.okButton.Click += new System.EventHandler(this.okButton_Click);
            // 
            // cancelButton
            // 
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(716, 33);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 9;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.Click += new System.EventHandler(this.cancelButton_Click);
            // 
            // hidePassphraseCheckBox
            // 
            this.hidePassphraseCheckBox.Appearance = System.Windows.Forms.Appearance.Button;
            this.hidePassphraseCheckBox.Location = new System.Drawing.Point(759, 4);
            this.hidePassphraseCheckBox.Name = "hidePassphraseCheckBox";
            this.hidePassphraseCheckBox.Size = new System.Drawing.Size(32, 23);
            this.hidePassphraseCheckBox.TabIndex = 2;
            this.hidePassphraseCheckBox.Text = "***";
            this.hidePassphraseCheckBox.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.hidePassphraseCheckBox.UseVisualStyleBackColor = true;
            // 
            // KeyPromptForm
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(800, 65);
            this.Controls.Add(this.hidePassphraseCheckBox);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.okButton);
            this.Controls.Add(this.passphraseLabel);
            this.Controls.Add(this.passphraseSecureTextBox);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "KeyPromptForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Enter Master Key";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private KeePass.UI.SecureTextBoxEx passphraseSecureTextBox;
        private System.Windows.Forms.Label passphraseLabel;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.CheckBox hidePassphraseCheckBox;
    }
}