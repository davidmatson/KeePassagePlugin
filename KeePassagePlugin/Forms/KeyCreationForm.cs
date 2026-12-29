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

            if (!items.Any(i => i.HasIdentity) && !MessageService.AskYesNo("You could be locked out of this " +
                "database." + MessageService.NewParagraph + "Nothing here shows that you can open it: each recipient " +
                "was added without its identity, or the check of its identity file was skipped or failed. Unless you " +
                "have an identity for one of them, nobody can get the database back for you." +
                MessageService.NewParagraph + "To be sure, choose No, and add your own with Add " +
                "Recipients from Identity File." + MessageService.NewParagraph + "Create the key anyway?",
                null, false, MessageBoxIcon.Warning))
            {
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
                OfferChecks(AddRecipientLines(text, null));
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

            OfferChecks(AddRecipientLines(text, path));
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
                        IdentityFiles.Describe(recipient) + " (from " + Path.GetFileName(path) + ")", file,
                        hasIdentity: true));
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

            // A wrong recipient would only be noticed when the database can't be opened.
            bool isChecked = MessageService.AskYesNo(file.Path + MessageService.NewParagraph +
                "Check now that this file can open what is encrypted to its recipient?" +
                MessageService.NewParagraph + string.Join(MessageService.NewLine, recipients) +
                MessageService.NewParagraph + "This runs the plugin, which may ask for a security key, a PIN or a " +
                "touch (or a tap on an NFC reader). If you choose No and the recipient is wrong, this file won't " +
                "open the database.");

            foreach (string text in recipients)
            {
                IRecipient recipient = Recipients.ParseOne(text, pluginCallbacks);
                string problem = isChecked ? FindMismatch(recipient, new LazyIdentityFile(
                    IdentityFiles.Quote(file.Path), () => identities, pluginCallbacks, this)) : null;

                if (problem == null || MessageService.AskYesNo(text + MessageService.NewParagraph + problem +
                    MessageService.NewParagraph + "Add this recipient anyway?", null, false, MessageBoxIcon.Warning))
                {
                    AddRecipient(new RecipientItem(recipient,
                        text + " (from " + Path.GetFileName(file.Path) + ")", file,
                        hasIdentity: isChecked && problem == null));
                }
            }
        }

        /// <summary>
        /// Offers to check that the user can open what is encrypted to recipients that were added without identities.
        /// One that passes goes on as a recipient of the identity file that it was checked with.
        /// </summary>
        void OfferChecks(IReadOnlyList<RecipientItem> added)
        {
            List<RecipientItem> items = added.Distinct().Where(item => !item.HasIdentity).ToList();

            for (int i = 0; i < items.Count; i++)
            {
                recipientsListBox.SelectedItem = items[i];
                bool hasMore = i + 1 < items.Count;

                if (!OfferCheck(items[i], hasMore))
                {
                    return;
                }
            }
        }

        /// <summary>Returns false if the user cancelled the checks of the recipients after this one too.</summary>
        bool OfferCheck(RecipientItem item, bool hasMore)
        {
            string question = item.Display + MessageService.NewParagraph + "Check now that you can open what is " +
                "encrypted to this recipient? Choose Yes if you have its identity file or SSH private key here. The " +
                "file is then also remembered for opening the database, and you can store it in the database if its " +
                "kind allows that." + MessageService.NewParagraph + "Choose No for someone else's recipient, or if " +
                "its identity is kept elsewhere." +
                (hasMore ? MessageService.NewParagraph + "Cancel skips the other recipients too." : string.Empty);

            while (true)
            {
                DialogResult answer = MessageService.Ask(question, null,
                    hasMore ? MessageBoxButtons.YesNoCancel : MessageBoxButtons.YesNo);

                if (answer != DialogResult.Yes)
                {
                    return answer != DialogResult.Cancel;
                }

                string path = AskForFile("Choose Identity File", "KeePassageIdentityFile");

                if (path == null)
                {
                    return true;
                }

                if (TryCheck(item, path))
                {
                    return true;
                }
            }
        }

        /// <summary>Checks a recipient with an identity file. Returns whether it passed.</summary>
        bool TryCheck(RecipientItem item, string path)
        {
            if (!TryLoadIdentityFile(path, out IReadOnlyList<IIdentity> identities, out _, out IdentityFile file))
            {
                return false;
            }

            string problem;

            try
            {
                // This asks again if an SSH key's passphrase is wrong.
                problem = FindMismatch(item.Recipient, new LazyIdentityFile(IdentityFiles.Quote(path),
                    () => identities, pluginCallbacks, this));
            }
            finally
            {
                foreach (IIdentity identity in identities)
                {
                    identity.Dispose();
                }
            }

            if (problem != null)
            {
                MessageService.ShowWarning(path, problem);
                return false;
            }

            AddRecipient(new RecipientItem(item.Recipient,
                IdentityFiles.Describe(item.Recipient) + " (from " + Path.GetFileName(path) + ")", file,
                hasIdentity: true));
            return true;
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

        /// <summary>
        /// Encrypts something to a recipient, and has the identity decrypt it. Returns what went wrong, or null.
        /// </summary>
        string FindMismatch(IRecipient recipient, IIdentity identity)
        {
            Cursor = Cursors.WaitCursor;

            try
            {
                KeyCreationFormResult key = pluginCallbacks.Run(() => resultProvider.Create(recipient));
                pluginCallbacks.Run(() =>
                    new KeyPromptFormResultProvider(key.EncryptedMasterKey).Create(identity));
                return null;
            }
            catch (OperationCanceledException)
            {
                return "The check was cancelled, so this file may not be able to open the database.";
            }
            catch (NoIdentityMatchException)
            {
                return "This file didn't open what was encrypted to this recipient. Either it is the recipient of " +
                    "another identity, or a plugin was told to go on without its security key.";
            }
            catch (Exception exception)
            {
                return "The check failed, so this file may not be able to open the database: " + exception.Message;
            }
            finally
            {
                Cursor = Cursors.Default;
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

        /// <summary>Returns what the list has for the lines that are valid.</summary>
        IReadOnlyList<RecipientItem> AddRecipientLines(string text, string recipientsFile)
        {
            var added = new List<RecipientItem>();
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
                    added.Add(AddRecipient(new RecipientItem(Recipients.ParseOne(line, pluginCallbacks), line)));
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

            return added;
        }

        /// <summary>
        /// Adds a recipient, unless it is there already. One that says where its identity is takes the place of the
        /// same one that doesn't. Returns the one that is in the list.
        /// </summary>
        RecipientItem AddRecipient(RecipientItem item)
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
                existing.HasIdentity |= item.HasIdentity; // It may have been added again to have it checked.
                item = existing;
            }

            recipientsListBox.SelectedItem = item;
            UpdateRecipientButtons();
            return item;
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
                HasIdentity = source != null;
            }

            public RecipientItem(IRecipient recipient, string display, IdentityFile file, bool hasIdentity)
                : this(recipient, display, IdentitySource.FromFile(file.Path))
            {
                File = file;
                HasIdentity = hasIdentity;
            }

            public IRecipient Recipient { get; }

            public string Display { get; }

            /// <summary>The identity file this recipient came from, if any.</summary>
            public IdentityFile File { get; }

            /// <summary>
            /// Whether the user has shown an identity that opens what is encrypted to this recipient. A plugin added by
            /// its name counts, as it encrypts to the same identity that it opens the database with.
            /// </summary>
            public bool HasIdentity { get; set; }

            /// <summary>Where to get this recipient's identity when opening the database, if that is known.</summary>
            public IdentitySource Source => File != null && File.IsStored ? File.Embedded : source;

            public override string ToString()
            {
                return File != null && File.IsStored ? Display + " - stored in the database" : Display;
            }
        }
    }
}
