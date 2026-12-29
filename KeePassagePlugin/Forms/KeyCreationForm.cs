using AgeSharp;
using KeePass.Resources;
using KeePass.UI;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    public partial class KeyCreationForm : Form
    {
        readonly PwInputControlGroup passphraseInputControlGroup = new PwInputControlGroup();
        readonly IOConnectionInfo ioInfo;
        readonly IKeyCreationFormResultProvider resultProvider;
        readonly PluginCallbacks pluginCallbacks;
        KeyCreationFormResult result;

        internal KeyCreationForm(IOConnectionInfo ioInfo, IKeyCreationFormResultProvider resultProvider)
        {
            this.ioInfo = ioInfo;
            this.resultProvider = resultProvider;
            pluginCallbacks = new PluginCallbacks(this);

            InitializeComponent();

            SecureTextBoxEx.InitEx(ref passphraseSecureTextBox);
            SecureTextBoxEx.InitEx(ref confirmPasphraseSecureTextBox);

            Text += " - " + ioInfo.Path;
            FormClosed += KeyCreationForm_FormClosed;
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
            string error = PassphraseRules.FindProblem(password, textLength);

            if (error != null)
            {
                return ValidationResult.CreateInvalid(error);
            }

            if (PassphraseRules.IsWeak(password))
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
                // Plugin recipients (such as age1yubikey1...) run their plugin here, which may prompt.
                IRecipient[] recipients = items.Select(i => i.Recipient).ToArray();
                KeyCreationFormResult created = pluginCallbacks.Run(() => resultProvider.Create(recipients));

                // Identity files and plugins used here are the natural ones to try when opening the database
                // later, in the same order. Those stored in the database are in that order there too.
                created.IdentitySources = items
                    .Where(i => i.Source != null)
                    .Select(i => i.Source)
                    .Distinct()
                    .ToList();
                created.EmbeddedIdentities = EmbeddedIdentities.Format(created.IdentitySources);

                return created;
            }
            catch (OperationCanceledException)
            {
                return null;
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

        void KeyCreationForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            pluginCallbacks.Dispose();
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

            IdentityFile file = (recipientsListBox.SelectedItem as RecipientItem)?.File;
            storeIdentityFileCheckBox.Enabled = file != null;
            storeIdentityFileCheckBox.Checked = file != null && file.IsStored;
        }

        // Not CheckedChanged, which is also raised when another recipient is selected.
        private void storeIdentityFileCheckBox_Click(object sender, EventArgs e)
        {
            IdentityFile file = (recipientsListBox.SelectedItem as RecipientItem)?.File;

            if (file == null)
            {
                return;
            }

            if (!file.IsStored && file.Problem != null)
            {
                MessageService.ShowWarning(file.Path, file.Problem);
            }
            else if (file.IsStored || MessageService.AskYesNo(file.Path + MessageService.NewParagraph + file.Warning +
                MessageService.NewParagraph + "Store it in the database?", null, false, MessageBoxIcon.Warning))
            {
                file.IsStored = !file.IsStored;
            }

            // Shows the change in the text of each of the file's recipients.
            for (int i = 0; i < recipientsListBox.Items.Count; i++)
            {
                if (((RecipientItem)recipientsListBox.Items[i]).File == file)
                {
                    recipientsListBox.Items[i] = recipientsListBox.Items[i];
                }
            }

            UpdateRecipientButtons();
        }

        private void addRecipientButton_Click(object sender, EventArgs e)
        {
            string text = TextInputForm.Ask(this, "Add Recipients",
                "Enter one or more recipients, one per line: age1... keys, age1pq... keys, plugin recipients " +
                "(such as age1yubikey1...), or SSH public keys (ssh-ed25519 or ssh-rsa).", multiline: true);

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

            if (path == null || !TryLoadIdentityFile(path, out IReadOnlyList<IIdentity> identities,
                out IReadOnlyList<string> listedRecipients, out IdentityFile file))
            {
                return;
            }

            try
            {
                foreach (IIdentity identity in identities.Where(identity => !(identity is PluginIdentity)))
                {
                    IRecipient recipient = IdentityFiles.GetRecipient(identity);
                    AddRecipient(new RecipientItem(recipient,
                        IdentityFiles.Describe(recipient) + " (from " + Path.GetFileName(path) + ")", file));
                }

                AddPluginRecipients(identities.OfType<PluginIdentity>().ToArray(), listedRecipients, file);
            }
            finally
            {
                foreach (IIdentity identity in identities)
                {
                    identity.Dispose();
                }
            }
        }

        /// <summary>
        /// Loads an identity file. The caller disposes its identities. Returns false if the user cancelled that, or has
        /// been told why it failed.
        /// </summary>
        bool TryLoadIdentityFile(string path, out IReadOnlyList<IIdentity> identities,
            out IReadOnlyList<string> listedRecipients, out IdentityFile file)
        {
            IReadOnlyList<string> foundRecipients = new string[0];
            identities = null;
            listedRecipients = null;
            file = null;

            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                string passphraseProblem = null;
                bool isWeak = false;
                identities = IdentityFiles.Load(bytes, path, pluginCallbacks, this, passphrase =>
                {
                    byte[] utf8 = Encoding.UTF8.GetBytes(passphrase);
                    passphraseProblem = PassphraseRules.FindProblem(utf8, passphrase.Length);
                    isWeak = PassphraseRules.IsWeak(utf8);
                    MemUtil.ZeroByteArray(utf8);
                }, text => foundRecipients = IdentityFiles.FindRecipients(text));
                listedRecipients = foundRecipients;
                file = GetIdentityFile(path, bytes, identities, passphraseProblem, isWeak);
                return true;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(path, exception.Message);
                return false;
            }
        }

        /// <summary>
        /// Adds the recipients of an identity file's plugin identities. They can't be derived from the identities, so
        /// they are those that the file lists, and the user is asked for the others.
        /// </summary>
        void AddPluginRecipients(PluginIdentity[] identities, IReadOnlyList<string> listedRecipients,
            IdentityFile file)
        {
            if (identities.Length == 0)
            {
                return;
            }

            List<string> recipients = listedRecipients.Where(IsRecipient).ToList();

            if (recipients.Count < identities.Length)
            {
                recipients.AddRange(AskForPluginRecipients(file.Path, identities.Length - recipients.Count));
            }

            recipients = recipients.Distinct().ToList();

            if (recipients.Count == 0)
            {
                return;
            }

            foreach (string text in recipients)
            {
                AddRecipient(new RecipientItem(Recipients.ParseOne(text, pluginCallbacks),
                    text + " (from " + Path.GetFileName(file.Path) + ")", file));
            }
        }

        /// <summary>Asks for recipients that an identity file doesn't list. Returns none if cancelled.</summary>
        IReadOnlyList<string> AskForPluginRecipients(string path, int count)
        {
            string prompt = path + MessageService.NewParagraph + (count == 1
                ? "This file has a plugin's identity, but not its recipient, which can't be worked out from the " +
                    "identity. Enter the recipient (age1...)."
                : $"This file has plugin identities, but not the recipients of {count} of them, which can't be " +
                    "worked out from the identities. Enter the recipients (age1...), one per line.") +
                " For a YubiKey, \"age-plugin-yubikey --list\" shows it.";

            while (true)
            {
                string text = TextInputForm.Ask(this, "Add Recipients from Identity File", prompt,
                    multiline: count > 1);

                if (text == null)
                {
                    return new string[0];
                }

                IReadOnlyList<string> recipients = IdentityFiles.FindRecipients(text);
                int lines = text.Split('\n').Count(line => line.Trim().Length > 0);

                if (recipients.Count > 0 && recipients.Count == lines && recipients.All(IsRecipient))
                {
                    return recipients;
                }

                MessageService.ShowWarning("That isn't a valid recipient. It has to be complete, and start with age1.");
            }
        }

        bool IsRecipient(string text)
        {
            try
            {
                Recipients.ParseOne(text, pluginCallbacks);
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>Works out whether an identity file can be stored in the database.</summary>
        IdentityFile GetIdentityFile(string path, byte[] bytes, IReadOnlyList<IIdentity> identities,
            string passphraseProblem, bool isWeak)
        {
            IdentitySource embedded = EmbeddedIdentities.FromFile(bytes, identities, out string problem);
            string warning;

            if (!IdentityFiles.IsEncrypted(bytes))
            {
                warning = "Anyone who has the database file will be able to see which YubiKey it is for, including " +
                    "its serial number, and so which databases are for the same one. They can't open the database " +
                    "without the YubiKey.";
            }
            else
            {
                warning = (isWeak ? "This file's passphrase is weak. " : string.Empty) +
                    "Anyone who has the database file can try to guess this file's passphrase, and KeePass's " +
                    "key derivation settings don't slow that down. Whoever guesses it can open the database, and " +
                    "anything else that is encrypted to a key in this file, now or later." +
                    MessageService.NewParagraph + "Only store a file that was made for this database alone, with a " +
                    "strong passphrase.";

                if (problem == null && passphraseProblem != null)
                {
                    problem = "This file's passphrase isn't good enough for a file that is stored in the database: " +
                        passphraseProblem;
                }
            }

            // The same file may already be in the list, for another of its recipients.
            return recipientsListBox.Items.Cast<RecipientItem>()
                .Select(item => item.File)
                .FirstOrDefault(file => file != null && file.Path == path && Equals(file.Embedded, embedded)) ??
                new IdentityFile(path, embedded, problem, warning);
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

        private void addPluginButton_Click(object sender, EventArgs e)
        {
            IdentitySource source = IdentitiesPromptForm.AskForPlugin(this);

            if (source == null)
            {
                return;
            }

            // Like age -e -j NAME: the plugin is given its bare identity to encrypt to, and the same plugin is
            // tried by name when opening the database.
            IRecipient recipient = PluginIdentity.FromPluginName(source.Value, pluginCallbacks).Recipient;
            AddRecipient(new RecipientItem(recipient, source.ToString(), source));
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
                    // ParseOne understands every recipient type, including plugins and SSH keys.
                    AddRecipient(new RecipientItem(Recipients.ParseOne(line, pluginCallbacks), line));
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

        /// <summary>An identity file that recipients came from.</summary>
        sealed class IdentityFile
        {
            public IdentityFile(string path, IdentitySource embedded, string problem, string warning)
            {
                Path = path;
                Embedded = embedded;
                Problem = problem;
                Warning = warning;
            }

            public string Path { get; }

            /// <summary>What it is once stored in the database. Null if its kind can't be.</summary>
            public IdentitySource Embedded { get; }

            /// <summary>Why it can't be stored in the database, or null.</summary>
            public string Problem { get; }

            /// <summary>What to know before storing it in the database.</summary>
            public string Warning { get; }

            /// <summary>Whether the user has chosen to store it in the database.</summary>
            public bool IsStored { get; set; }
        }

        sealed class RecipientItem
        {
            readonly IdentitySource source;

            public RecipientItem(IRecipient recipient, string display, IdentitySource source = null)
            {
                Recipient = recipient;
                Display = display;
                this.source = source;
            }

            public RecipientItem(IRecipient recipient, string display, IdentityFile file)
                : this(recipient, display, IdentitySource.FromFile(file.Path))
            {
                File = file;
            }

            public IRecipient Recipient { get; }

            public string Display { get; }

            /// <summary>The identity file this recipient came from, if any.</summary>
            public IdentityFile File { get; }

            /// <summary>Where to get this recipient's identity when opening the database, if that is known.</summary>
            public IdentitySource Source => File != null && File.IsStored ? File.Embedded : source;

            public override string ToString()
            {
                return File != null && File.IsStored ? Display + " - stored in the database" : Display;
            }
        }
    }
}
