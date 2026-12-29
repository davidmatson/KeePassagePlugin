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
            this.recipientsRadioButton = new System.Windows.Forms.RadioButton();
            this.recipientsGroupBox = new System.Windows.Forms.GroupBox();
            this.removeRecipientButton = new System.Windows.Forms.Button();
            this.addRecipientButton = new System.Windows.Forms.Button();
            this.addIdentityFileButton = new System.Windows.Forms.Button();
            this.recipientsListBox = new System.Windows.Forms.ListBox();
            this.passphraseRadioButton = new System.Windows.Forms.RadioButton();
            this.passphraseGroupBox = new System.Windows.Forms.GroupBox();
            this.addRecipientsFileButton = new System.Windows.Forms.Button();
            this.addPluginButton = new System.Windows.Forms.Button();
            this.moveUpButton = new System.Windows.Forms.Button();
            this.moveDownButton = new System.Windows.Forms.Button();
            this.storeIdentityFileCheckBox = new System.Windows.Forms.CheckBox();
            this.recipientsGroupBox.SuspendLayout();
            this.passphraseGroupBox.SuspendLayout();
            this.SuspendLayout();
            // 
            // passphraseSecureTextBox
            // 
            this.passphraseSecureTextBox.Location = new System.Drawing.Point(114, 19);
            this.passphraseSecureTextBox.Name = "passphraseSecureTextBox";
            this.passphraseSecureTextBox.Size = new System.Drawing.Size(614, 20);
            this.passphraseSecureTextBox.TabIndex = 1;
            // 
            // confirmPasphraseSecureTextBox
            // 
            this.confirmPasphraseSecureTextBox.Location = new System.Drawing.Point(115, 47);
            this.confirmPasphraseSecureTextBox.Name = "confirmPasphraseSecureTextBox";
            this.confirmPasphraseSecureTextBox.Size = new System.Drawing.Size(614, 20);
            this.confirmPasphraseSecureTextBox.TabIndex = 4;
            // 
            // passphraseQualityProgressBar
            // 
            this.passphraseQualityProgressBar.Location = new System.Drawing.Point(115, 73);
            this.passphraseQualityProgressBar.Name = "passphraseQualityProgressBar";
            this.passphraseQualityProgressBar.Size = new System.Drawing.Size(601, 16);
            this.passphraseQualityProgressBar.TabIndex = 6;
            this.passphraseQualityProgressBar.TabStop = false;
            this.passphraseQualityProgressBar.Text = "qualityProgressBar1";
            // 
            // passphraseLabel
            // 
            this.passphraseLabel.AutoSize = true;
            this.passphraseLabel.Location = new System.Drawing.Point(6, 24);
            this.passphraseLabel.Name = "passphraseLabel";
            this.passphraseLabel.Size = new System.Drawing.Size(65, 13);
            this.passphraseLabel.TabIndex = 0;
            this.passphraseLabel.Text = "&Passphrase:";
            // 
            // okButton
            // 
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.Location = new System.Drawing.Point(635, 362);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(75, 23);
            this.okButton.TabIndex = 2;
            this.okButton.Text = "OK";
            this.okButton.UseVisualStyleBackColor = true;
            this.okButton.Click += new System.EventHandler(this.okButton_Click);
            // 
            // cancelButton
            // 
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(716, 362);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(75, 23);
            this.cancelButton.TabIndex = 3;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.UseVisualStyleBackColor = true;
            this.cancelButton.Click += new System.EventHandler(this.cancelButton_Click);
            // 
            // confirmPassphraseLabel
            // 
            this.confirmPassphraseLabel.AutoSize = true;
            this.confirmPassphraseLabel.Location = new System.Drawing.Point(6, 50);
            this.confirmPassphraseLabel.Name = "confirmPassphraseLabel";
            this.confirmPassphraseLabel.Size = new System.Drawing.Size(103, 13);
            this.confirmPassphraseLabel.TabIndex = 3;
            this.confirmPassphraseLabel.Text = "&Confirm Passphrase:";
            // 
            // estimatedQualityLabel
            // 
            this.estimatedQualityLabel.AutoSize = true;
            this.estimatedQualityLabel.Location = new System.Drawing.Point(6, 73);
            this.estimatedQualityLabel.Name = "estimatedQualityLabel";
            this.estimatedQualityLabel.Size = new System.Drawing.Size(91, 13);
            this.estimatedQualityLabel.TabIndex = 5;
            this.estimatedQualityLabel.Text = "Estimated Quality:";
            // 
            // hidePassphraseCheckBox
            // 
            this.hidePassphraseCheckBox.Appearance = System.Windows.Forms.Appearance.Button;
            this.hidePassphraseCheckBox.Location = new System.Drawing.Point(734, 19);
            this.hidePassphraseCheckBox.Name = "hidePassphraseCheckBox";
            this.hidePassphraseCheckBox.Size = new System.Drawing.Size(32, 23);
            this.hidePassphraseCheckBox.TabIndex = 2;
            this.hidePassphraseCheckBox.Text = "***";
            this.hidePassphraseCheckBox.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.hidePassphraseCheckBox.UseVisualStyleBackColor = true;
            // 
            // passphraseQualityLabel
            // 
            this.passphraseQualityLabel.Location = new System.Drawing.Point(722, 76);
            this.passphraseQualityLabel.Name = "passphraseQualityLabel";
            this.passphraseQualityLabel.Size = new System.Drawing.Size(50, 13);
            this.passphraseQualityLabel.TabIndex = 7;
            this.passphraseQualityLabel.Text = "1 ch.";
            this.passphraseQualityLabel.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // recipientsRadioButton
            // 
            this.recipientsRadioButton.AutoSize = true;
            this.recipientsRadioButton.Checked = true;
            this.recipientsRadioButton.Location = new System.Drawing.Point(12, 12);
            this.recipientsRadioButton.Name = "recipientsRadioButton";
            this.recipientsRadioButton.Size = new System.Drawing.Size(119, 17);
            this.recipientsRadioButton.TabIndex = 0;
            this.recipientsRadioButton.TabStop = true;
            this.recipientsRadioButton.Text = "Use age &recipients";
            this.recipientsRadioButton.UseVisualStyleBackColor = true;
            this.recipientsRadioButton.CheckedChanged += new System.EventHandler(this.recipientsRadioButton_CheckedChanged);
            // 
            // recipientsGroupBox
            // 
            this.recipientsGroupBox.Controls.Add(this.recipientsListBox);
            this.recipientsGroupBox.Controls.Add(this.addRecipientButton);
            this.recipientsGroupBox.Controls.Add(this.addRecipientsFileButton);
            this.recipientsGroupBox.Controls.Add(this.addIdentityFileButton);
            this.recipientsGroupBox.Controls.Add(this.addPluginButton);
            this.recipientsGroupBox.Controls.Add(this.removeRecipientButton);
            this.recipientsGroupBox.Controls.Add(this.moveUpButton);
            this.recipientsGroupBox.Controls.Add(this.moveDownButton);
            this.recipientsGroupBox.Controls.Add(this.storeIdentityFileCheckBox);
            this.recipientsGroupBox.Location = new System.Drawing.Point(12, 38);
            this.recipientsGroupBox.Name = "recipientsGroupBox";
            this.recipientsGroupBox.Size = new System.Drawing.Size(779, 182);
            this.recipientsGroupBox.TabIndex = 11;
            this.recipientsGroupBox.TabStop = false;
            // 
            // recipientsListBox
            // 
            this.recipientsListBox.FormattingEnabled = true;
            this.recipientsListBox.HorizontalScrollbar = true;
            this.recipientsListBox.Location = new System.Drawing.Point(6, 19);
            this.recipientsListBox.Name = "recipientsListBox";
            this.recipientsListBox.Size = new System.Drawing.Size(680, 95);
            this.recipientsListBox.TabIndex = 0;
            this.recipientsListBox.SelectedIndexChanged += new System.EventHandler(this.recipientsListBox_SelectedIndexChanged);
            // 
            // addRecipientButton
            // 
            this.addRecipientButton.Location = new System.Drawing.Point(6, 121);
            this.addRecipientButton.Name = "addRecipientButton";
            this.addRecipientButton.Size = new System.Drawing.Size(110, 23);
            this.addRecipientButton.TabIndex = 1;
            this.addRecipientButton.Text = "&Add Recipients...";
            this.addRecipientButton.UseVisualStyleBackColor = true;
            this.addRecipientButton.Click += new System.EventHandler(this.addRecipientButton_Click);
            // 
            // addRecipientsFileButton
            // 
            this.addRecipientsFileButton.Location = new System.Drawing.Point(122, 121);
            this.addRecipientsFileButton.Name = "addRecipientsFileButton";
            this.addRecipientsFileButton.Size = new System.Drawing.Size(130, 23);
            this.addRecipientsFileButton.TabIndex = 2;
            this.addRecipientsFileButton.Text = "Add Recipients &File...";
            this.addRecipientsFileButton.UseVisualStyleBackColor = true;
            this.addRecipientsFileButton.Click += new System.EventHandler(this.addRecipientsFileButton_Click);
            // 
            // addIdentityFileButton
            // 
            this.addIdentityFileButton.Location = new System.Drawing.Point(258, 121);
            this.addIdentityFileButton.Name = "addIdentityFileButton";
            this.addIdentityFileButton.Size = new System.Drawing.Size(200, 23);
            this.addIdentityFileButton.TabIndex = 3;
            this.addIdentityFileButton.Text = "Add Recipients from &Identity File...";
            this.addIdentityFileButton.UseVisualStyleBackColor = true;
            this.addIdentityFileButton.Click += new System.EventHandler(this.addIdentityFileButton_Click);
            //
            // addPluginButton
            //
            this.addPluginButton.Location = new System.Drawing.Point(464, 121);
            this.addPluginButton.Name = "addPluginButton";
            this.addPluginButton.Size = new System.Drawing.Size(100, 23);
            this.addPluginButton.TabIndex = 4;
            this.addPluginButton.Text = "Add Plu&gin...";
            this.addPluginButton.UseVisualStyleBackColor = true;
            this.addPluginButton.Click += new System.EventHandler(this.addPluginButton_Click);
            //
            // removeRecipientButton
            //
            this.removeRecipientButton.Enabled = false;
            this.removeRecipientButton.Location = new System.Drawing.Point(692, 19);
            this.removeRecipientButton.Name = "removeRecipientButton";
            this.removeRecipientButton.Size = new System.Drawing.Size(75, 23);
            this.removeRecipientButton.TabIndex = 5;
            this.removeRecipientButton.Text = "R&emove";
            this.removeRecipientButton.UseVisualStyleBackColor = true;
            this.removeRecipientButton.Click += new System.EventHandler(this.removeRecipientButton_Click);
            //
            // moveUpButton
            //
            this.moveUpButton.Enabled = false;
            this.moveUpButton.Location = new System.Drawing.Point(692, 48);
            this.moveUpButton.Name = "moveUpButton";
            this.moveUpButton.Size = new System.Drawing.Size(75, 23);
            this.moveUpButton.TabIndex = 6;
            this.moveUpButton.Text = "Move &Up";
            this.moveUpButton.UseVisualStyleBackColor = true;
            this.moveUpButton.Click += new System.EventHandler(this.moveUpButton_Click);
            //
            // moveDownButton
            //
            this.moveDownButton.Enabled = false;
            this.moveDownButton.Location = new System.Drawing.Point(692, 77);
            this.moveDownButton.Name = "moveDownButton";
            this.moveDownButton.Size = new System.Drawing.Size(75, 23);
            this.moveDownButton.TabIndex = 7;
            this.moveDownButton.Text = "Move &Down";
            this.moveDownButton.UseVisualStyleBackColor = true;
            this.moveDownButton.Click += new System.EventHandler(this.moveDownButton_Click);
            //
            // storeIdentityFileCheckBox
            //
            this.storeIdentityFileCheckBox.AutoSize = true;
            this.storeIdentityFileCheckBox.Enabled = false;
            this.storeIdentityFileCheckBox.Location = new System.Drawing.Point(6, 152);
            this.storeIdentityFileCheckBox.Name = "storeIdentityFileCheckBox";
            this.storeIdentityFileCheckBox.Size = new System.Drawing.Size(500, 17);
            this.storeIdentityFileCheckBox.TabIndex = 8;
            this.storeIdentityFileCheckBox.Text = "&Store the selected recipient's identity file in the database, so that opening it doesn't need the file";
            this.storeIdentityFileCheckBox.UseVisualStyleBackColor = true;
            this.storeIdentityFileCheckBox.Click += new System.EventHandler(this.storeIdentityFileCheckBox_Click);
            // 
            // passphraseRadioButton
            // 
            this.passphraseRadioButton.AutoSize = true;
            this.passphraseRadioButton.Location = new System.Drawing.Point(12, 226);
            this.passphraseRadioButton.Name = "passphraseRadioButton";
            this.passphraseRadioButton.Size = new System.Drawing.Size(129, 17);
            this.passphraseRadioButton.TabIndex = 1;
            this.passphraseRadioButton.Text = "Use age passphrase";
            this.passphraseRadioButton.UseVisualStyleBackColor = true;
            this.passphraseRadioButton.CheckedChanged += new System.EventHandler(this.passphraseRadioButton_CheckedChanged);
            // 
            // passphraseGroupBox
            // 
            this.passphraseGroupBox.Controls.Add(this.passphraseSecureTextBox);
            this.passphraseGroupBox.Controls.Add(this.confirmPasphraseSecureTextBox);
            this.passphraseGroupBox.Controls.Add(this.passphraseQualityProgressBar);
            this.passphraseGroupBox.Controls.Add(this.passphraseLabel);
            this.passphraseGroupBox.Controls.Add(this.passphraseQualityLabel);
            this.passphraseGroupBox.Controls.Add(this.confirmPassphraseLabel);
            this.passphraseGroupBox.Controls.Add(this.hidePassphraseCheckBox);
            this.passphraseGroupBox.Controls.Add(this.estimatedQualityLabel);
            this.passphraseGroupBox.Enabled = false;
            this.passphraseGroupBox.Location = new System.Drawing.Point(12, 252);
            this.passphraseGroupBox.Name = "passphraseGroupBox";
            this.passphraseGroupBox.Size = new System.Drawing.Size(778, 104);
            this.passphraseGroupBox.TabIndex = 11;
            this.passphraseGroupBox.TabStop = false;
            // 
            // KeyCreationForm
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(800, 394);
            this.Controls.Add(this.passphraseGroupBox);
            this.Controls.Add(this.recipientsGroupBox);
            this.Controls.Add(this.passphraseRadioButton);
            this.Controls.Add(this.recipientsRadioButton);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.okButton);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "KeyCreationForm";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Create/Change Master Key";
            this.Load += new System.EventHandler(this.KeyCreationForm_Load);
            this.MouseClick += new System.Windows.Forms.MouseEventHandler(this.KeyCreationForm_MouseClick);
            this.recipientsGroupBox.ResumeLayout(false);
            this.recipientsGroupBox.PerformLayout();
            this.passphraseGroupBox.ResumeLayout(false);
            this.passphraseGroupBox.PerformLayout();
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
        private System.Windows.Forms.RadioButton recipientsRadioButton;
        private System.Windows.Forms.GroupBox recipientsGroupBox;
        private System.Windows.Forms.RadioButton passphraseRadioButton;
        private System.Windows.Forms.GroupBox passphraseGroupBox;
        private System.Windows.Forms.Button removeRecipientButton;
        private System.Windows.Forms.Button addRecipientButton;
        private System.Windows.Forms.Button addIdentityFileButton;
        private System.Windows.Forms.ListBox recipientsListBox;
        private System.Windows.Forms.Button addRecipientsFileButton;
        private System.Windows.Forms.Button addPluginButton;
        private System.Windows.Forms.Button moveUpButton;
        private System.Windows.Forms.Button moveDownButton;
        private System.Windows.Forms.CheckBox storeIdentityFileCheckBox;
    }
}