using AgeSharp;
using KeePass;
using KeePass.Resources;
using KeePass.UI;
using KeePassLib.Cryptography;
using KeePassLib.Keys;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    public partial class KeyCreationForm : Form
    {
        readonly PwInputControlGroup passphraseInputControlGroup = new PwInputControlGroup();
        readonly IOConnectionInfo ioInfo;
        readonly IKeyCreationFormResultProvider resultProvider;
        KeyCreationFormResult result;

        internal KeyCreationForm(IOConnectionInfo ioInfo, IKeyCreationFormResultProvider resultProvider)
        {
            this.ioInfo = ioInfo;
            this.resultProvider = resultProvider;

            InitializeComponent();

            SecureTextBoxEx.InitEx(ref passphraseSecureTextBox);
            SecureTextBoxEx.InitEx(ref confirmPasphraseSecureTextBox);

            Text += " - " + ioInfo.Path;
        }

        internal static KeyCreationFormResult ShowDialogTyped(IOConnectionInfo ioInfo,
            IKeyCreationFormResultProvider resultProvider)
        {
            using (KeyCreationForm form = new KeyCreationForm(ioInfo, resultProvider))
            {
                form.ShowDialog();
                return form.result;
            }
        }

        ValidationResult ValidateMasterPassword(byte[] password, int textLength)
        {
            uint minLength = Program.Config.Security.MasterPassword.MinimumLength;

            if (textLength < minLength)
            {
                return ValidationResult.CreateInvalid(KPRes.MasterPasswordMinLengthFailed.Replace(@"{PARAM}",
                    minLength.ToString()));
            }

            uint minQuality = Program.Config.Security.MasterPassword.MinimumQuality;
            uint quality = QualityEstimation.EstimatePasswordBits(password);

            if (quality < minQuality)
            {
                return ValidationResult.CreateInvalid(KPRes.MasterPasswordMinQualityFailed.Replace(@"{PARAM}",
                    minQuality.ToString()));
            }

            string error = Program.KeyValidatorPool.Validate(password, KeyValidationType.MasterPassword);

            if (error != null)
            {
                return ValidationResult.CreateInvalid(error);
            }

            if (textLength == 0)
            {
                return ValidationResult.CreateInvalid("The passphrase can't be empty.");
            }

            const uint QualityBitsWeak = 79;

            if (quality <= QualityBitsWeak)
            {
                string prompt = KPRes.MasterPasswordWeak + MessageService.NewParagraph + KPRes.MasterPasswordConfirm;

                if (!MessageService.AskYesNo(prompt, null, false, MessageBoxIcon.Warning))
                {
                    return ValidationResult.CreateInvalid();
                }
            }

            return ValidationResult.CreateValid();
        }

        byte[] GetValidatedPassphrase()
        {
            try
            {
                byte[] passphrase = passphraseSecureTextBox.TextEx.ReadUtf8();

                if (!passphraseInputControlGroup.ValidateData(true))
                {
                    return null;
                }

                ValidationResult validationResult = ValidateMasterPassword(passphrase,
                    passphraseSecureTextBox.TextLength);

                if (!validationResult.IsValid)
                {
                    if (validationResult.Error != null)
                    {
                        MessageService.ShowWarning(validationResult.Error);
                    }

                    return null;
                }

                return passphrase;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(exception);
                return null;
            }
        }

        void KeyCreationForm_Load(object sender, EventArgs e)
        {
            passphraseInputControlGroup.Attach(passphraseSecureTextBox, hidePassphraseCheckBox, confirmPassphraseLabel,
                confirmPasphraseSecureTextBox, estimatedQualityLabel, passphraseQualityProgressBar,
                passphraseQualityLabel, toolTip, this, true, bSecureDesktopMode: false);
        }

        void okButton_Click(object sender, EventArgs e)
        {
            result = passphraseRadioButton.Checked ? CreatePassphraseResult() : CreateRecipientsResult();

            if (result == null)
            {
                DialogResult = DialogResult.None;
            }
        }

        KeyCreationFormResult CreatePassphraseResult()
        {
            byte[] passphrase = GetValidatedPassphrase();

            if (passphrase == null)
            {
                return null;
            }

            try
            {
                using (Passphrase recipient = Passphrase.FromUtf8(passphrase))
                {
                    return resultProvider.Create(recipient);
                }
            }
            finally
            {
                MemUtil.ZeroByteArray(passphrase);
            }
        }

        KeyCreationFormResult CreateRecipientsResult()
        {
            List<RecipientItem> items = recipientsListBox.Items.Cast<RecipientItem>().ToList();

            if (items.Count == 0)
            {
                MessageService.ShowWarning("Add at least one recipient.");
                return null;
            }

            Cursor = Cursors.WaitCursor;

            try
            {
                KeyCreationFormResult created = resultProvider.Create(items.Select(i => i.Recipient).ToArray());

                // Identity files used here are the natural ones to try when opening the database later, in the same
                // order.
                created.IdentitySources = items
                    .Where(i => i.Source != null)
                    .Select(i => i.Source)
                    .Distinct()
                    .ToList();

                return created;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(exception.Message);
                return null;
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        void cancelButton_Click(object sender, EventArgs e)
        {
            result = null;
        }

        private void KeyCreationForm_MouseClick(object sender, MouseEventArgs e)
        {
            if (recipientsGroupBox.Bounds.Contains(e.Location))
            {
                recipientsRadioButton.Checked = true;
            }

            if (passphraseGroupBox.Bounds.Contains(e.Location))
            {
                passphraseRadioButton.Checked = true;
            }
        }

        private void recipientsRadioButton_CheckedChanged(object sender, EventArgs e)
        {
            recipientsGroupBox.Enabled = recipientsRadioButton.Checked;
        }

        private void passphraseRadioButton_CheckedChanged(object sender, EventArgs e)
        {
            passphraseGroupBox.Enabled = passphraseRadioButton.Checked;
        }

        private void recipientsListBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateRecipientButtons();
        }

        void UpdateRecipientButtons()
        {
            int index = recipientsListBox.SelectedIndex;
            removeRecipientButton.Enabled = index != -1;
            moveUpButton.Enabled = index > 0;
            moveDownButton.Enabled = index != -1 && index + 1 < recipientsListBox.Items.Count;
        }

        private void addRecipientButton_Click(object sender, EventArgs e)
        {
            string text = TextInputForm.Ask(this, "Add Recipients",
                "Enter one or more recipients, one per line: age1... keys, age1pq... keys, or SSH public keys " +
                "(ssh-ed25519 or ssh-rsa).", multiline: true);

            if (text != null)
            {
                AddRecipientLines(text, null);
            }
        }

        private void addRecipientsFileButton_Click(object sender, EventArgs e)
        {
            string path = AskForFile("Add Recipients File", "KeePassageRecipientsFile");

            if (path == null)
            {
                return;
            }

            string text;

            try
            {
                text = File.ReadAllText(path);
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(path, exception.Message);
                return;
            }

            AddRecipientLines(text, path);
        }

        private void addIdentityFileButton_Click(object sender, EventArgs e)
        {
            string path = AskForFile("Add Recipients from Identity File", "KeePassageIdentityFile");

            if (path == null)
            {
                return;
            }

            IReadOnlyList<IIdentity> identities;

            try
            {
                identities = IdentityFiles.Load(path, this);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(path, exception.Message);
                return;
            }

            foreach (IIdentity identity in identities)
            {
                IRecipient recipient = IdentityFiles.GetRecipient(identity);
                identity.Dispose(); // Only the public key is needed here.
                AddRecipient(new RecipientItem(recipient,
                    IdentityFiles.Describe(recipient) + " (from " + Path.GetFileName(path) + ")",
                    IdentitySource.FromFile(path)));
            }
        }

        private void removeRecipientButton_Click(object sender, EventArgs e)
        {
            int index = recipientsListBox.SelectedIndex;

            if (index == -1)
            {
                return;
            }

            recipientsListBox.Items.RemoveAt(index);
            recipientsListBox.SelectedIndex = Math.Min(index, recipientsListBox.Items.Count - 1);
            UpdateRecipientButtons();
        }

        private void moveUpButton_Click(object sender, EventArgs e)
        {
            MoveSelectedRecipient(-1);
        }

        private void moveDownButton_Click(object sender, EventArgs e)
        {
            MoveSelectedRecipient(1);
        }

        void MoveSelectedRecipient(int offset)
        {
            int index = recipientsListBox.SelectedIndex;
            int newIndex = index + offset;

            if (index == -1 || newIndex < 0 || newIndex >= recipientsListBox.Items.Count)
            {
                return;
            }

            object item = recipientsListBox.Items[index];
            recipientsListBox.Items.RemoveAt(index);
            recipientsListBox.Items.Insert(newIndex, item);
            recipientsListBox.SelectedIndex = newIndex;
            UpdateRecipientButtons();
        }

        void AddRecipientLines(string text, string recipientsFile)
        {
            var errors = new List<string>();

            foreach (string rawLine in text.Split('\n'))
            {
                string line = rawLine.Trim();

                if (line.Length == 0 || line.StartsWith("#"))
                {
                    continue;
                }

                try
                {
                    // ParseOne understands every recipient type, including SSH keys.
                    AddRecipient(new RecipientItem(Recipients.ParseOne(line), line));
                }
                catch (Exception exception)
                {
                    errors.Add(line + ": " + exception.Message);
                }
            }

            if (errors.Count > 0)
            {
                MessageService.ShowWarning(recipientsFile ?? string.Empty,
                    "These lines aren't valid age recipients:" + MessageService.NewParagraph +
                    string.Join(MessageService.NewLine, errors));
            }
        }

        /// <summary>
        /// Adds a recipient, unless it is there already. One that says where its identity is takes the place of the
        /// same one that doesn't.
        /// </summary>
        void AddRecipient(RecipientItem item)
        {
            RecipientItem existing = recipientsListBox.Items.Cast<RecipientItem>()
                .FirstOrDefault(i => i.Recipient.ToString() == item.Recipient.ToString() &&
                    (i.Display == item.Display || i.Source == null || item.Source == null));

            if (existing == null)
            {
                recipientsListBox.Items.Add(item);
            }
            else if (existing.Source == null && item.Source != null)
            {
                recipientsListBox.Items[recipientsListBox.Items.IndexOf(existing)] = item;
            }
            else
            {
                item = existing;
            }

            recipientsListBox.SelectedItem = item;
            UpdateRecipientButtons();
        }

        static string AskForFile(string title, string context)
        {
            OpenFileDialogEx dialog = UIUtil.CreateOpenFileDialog(title, "All Files (*.*)|*.*", 1, null, false,
                context);
            return dialog.ShowDialog() == DialogResult.OK ? dialog.FileName : null;
        }

        sealed class RecipientItem
        {
            public RecipientItem(IRecipient recipient, string display, IdentitySource source = null)
            {
                Recipient = recipient;
                Display = display;
                Source = source;
            }

            public IRecipient Recipient { get; }

            public string Display { get; }

            /// <summary>The identity file this recipient came from, if any.</summary>
            public IdentitySource Source { get; }

            public override string ToString()
            {
                return Display;
            }
        }
    }
}
