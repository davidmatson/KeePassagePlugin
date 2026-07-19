namespace KeePassagePlugin.Forms
{
    partial class KeyCreationForm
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
            this.components = new System.ComponentModel.Container();
            this.passphraseSecureTextBox = new KeePass.UI.SecureTextBoxEx();
            this.confirmPasphraseSecureTextBox = new KeePass.UI.SecureTextBoxEx();
            this.passphraseQualityProgressBar = new KeePass.UI.QualityProgressBar();
            this.passphraseLabel = new System.Windows.Forms.Label();
            this.okButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.confirmPassphraseLabel = new System.Windows.Forms.Label();
            this.estimatedQualityLabel = new System.Windows.Forms.Label();
            this.hidePassphraseCheckBox = new System.Windows.Forms.CheckBox();
            this.passphraseQualityLabel = new System.Windows.Forms.Label();
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.SuspendLayout();
            // 
            // passphraseSecureTextBox
            // 
            this.passphraseSecureTextBox.Location = new System.Drawing.Point(119, 6);
            this.passphraseSecureTextBox.Name = "passphraseSecureTextBox";
            this.passphraseSecureTextBox.Size = new System.Drawing.Size(634, 20);
            this.passphraseSecureTextBox.TabIndex = 1;
            // 
            // confirmPasphraseSecureTextBox
            // 
            this.confirmPasphraseSecureTextBox.Location = new System.Drawing.Point(119, 32);
            this.confirmPasphraseSecureTextBox.Name = "confirmPasphraseSecureTextBox";
            this.confirmPasphraseSecureTextBox.Size = new System.Drawing.Size(634, 20);
            this.confirmPasphraseSecureTextBox.TabIndex = 4;
            // 
            // passphraseQualityProgressBar
            // 
            this.passphraseQualityProgressBar.Location = new System.Drawing.Point(119, 58);
            this.passphraseQualityProgressBar.Name = "passphraseQualityProgressBar";
            this.passphraseQualityProgressBar.Size = new System.Drawing.Size(613, 16);
            this.passphraseQualityProgressBar.TabIndex = 6;
            this.passphraseQualityProgressBar.TabStop = false;
            this.passphraseQualityProgressBar.Text = "qualityProgressBar1";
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
            this.okButton.Location = new System.Drawing.Point(632, 80);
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
            this.cancelButton.Location = new System.Drawing.Point(713, 80);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 9;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.Click += new System.EventHandler(this.cancelButton_Click);
            // 
            // confirmPassphraseLabel
            // 
            this.confirmPassphraseLabel.AutoSize = true;
            this.confirmPassphraseLabel.Location = new System.Drawing.Point(3, 35);
            this.confirmPassphraseLabel.Name = "confirmPassphraseLabel";
            this.confirmPassphraseLabel.Size = new System.Drawing.Size(103, 13);
            this.confirmPassphraseLabel.TabIndex = 3;
            this.confirmPassphraseLabel.Text = "&Confirm Passphrase:";
            // 
            // estimatedQualityLabel
            // 
            this.estimatedQualityLabel.AutoSize = true;
            this.estimatedQualityLabel.Location = new System.Drawing.Point(3, 58);
            this.estimatedQualityLabel.Name = "estimatedQualityLabel";
            this.estimatedQualityLabel.Size = new System.Drawing.Size(91, 13);
            this.estimatedQualityLabel.TabIndex = 5;
            this.estimatedQualityLabel.Text = "Estimated Quality:";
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
            // passphraseQualityLabel
            // 
            this.passphraseQualityLabel.Location = new System.Drawing.Point(738, 61);
            this.passphraseQualityLabel.Name = "passphraseQualityLabel";
            this.passphraseQualityLabel.Size = new System.Drawing.Size(50, 13);
            this.passphraseQualityLabel.TabIndex = 7;
            this.passphraseQualityLabel.Text = "1 ch.";
            this.passphraseQualityLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // KeyCreationForm
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(800, 112);
            this.Controls.Add(this.passphraseQualityLabel);
            this.Controls.Add(this.hidePassphraseCheckBox);
            this.Controls.Add(this.estimatedQualityLabel);
            this.Controls.Add(this.confirmPassphraseLabel);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.okButton);
            this.Controls.Add(this.passphraseLabel);
            this.Controls.Add(this.passphraseQualityProgressBar);
            this.Controls.Add(this.confirmPasphraseSecureTextBox);
            this.Controls.Add(this.passphraseSecureTextBox);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "KeyCreationForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Create/Change Master Key";
            this.Load += new System.EventHandler(this.KeyCreationForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private KeePass.UI.SecureTextBoxEx passphraseSecureTextBox;
        private KeePass.UI.SecureTextBoxEx confirmPasphraseSecureTextBox;
        private KeePass.UI.QualityProgressBar passphraseQualityProgressBar;
        private System.Windows.Forms.Label passphraseLabel;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.Label confirmPassphraseLabel;
        private System.Windows.Forms.Label estimatedQualityLabel;
        private System.Windows.Forms.CheckBox hidePassphraseCheckBox;
        private System.Windows.Forms.Label passphraseQualityLabel;
        private System.Windows.Forms.ToolTip toolTip;
    }
}