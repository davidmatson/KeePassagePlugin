using KeePassagePlugin;
using KeePassagePlugin.Forms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using static DialogTests.CreatingTests;
using static DialogTests.Driver;
using static DialogTests.OpeningTests;
using static DialogTests.Results;
using static DialogTests.TestFiles;

namespace DialogTests
{
    /// <summary>Identities stored in the database: choosing them in one dialog, and using them in the other.</summary>
    static class StoredIdentityTests
    {
        const string filePrompt = "PROMPT Enter the passphrase for the identity file stored in this database:";
        const string insertYubiKey = "BOX Please insert YubiKey";

        static CheckBox StoreCheckBox(Form form)
        {
            return Get<CheckBox>(form, "storeIdentityFileCheckBox");
        }

        /// <summary>Selects a recipient, and clicks the check box that stores its identity file.</summary>
        static void ClickStore(Form form, int item)
        {
            ListOf(form).SelectedIndex = item;
            ClickControl(form, "storeIdentityFileCheckBox");
        }

        static string Stored(KeyCreationFormResult key)
        {
            return key?.EmbeddedIdentities == null ? null : Encoding.UTF8.GetString(key.EmbeddedIdentities);
        }

        static string YubiKeyIdentity => PluginIdentityText("yubikey");

        /// <summary>
        /// Opens a database as KeePassageProvider does, with the identities that this computer remembers for it and
        /// those stored in it.
        /// </summary>
        static bool OpensWithStored(KeyCreationFormResult key, string stored, out IReadOnlyList<IdentitySource> listed)
        {
            IReadOnlyList<IdentitySource> sources = IdentitySourceStore.Load(Database,
                EmbeddedIdentities.Parse(stored == null ? null : Encoding.UTF8.GetBytes(stored)));
            listed = sources;
            return Opens(key, sources.ToArray());
        }

        static bool OpensWithStored(KeyCreationFormResult key, string stored)
        {
            return OpensWithStored(key, stored, out _);
        }

        static void Remember(params IdentitySource[] sources)
        {
            IdentitySourceStore.Save(Database, sources);
        }

        public static void Storing()
        {
            foreach (string name in new[] { "x-protected.txt", "x-protected-armored.txt" })
            {
                List<string> items = null;
                KeyCreationFormResult key = Create(1, form =>
                {
                    AddFile(form, name);
                    ClickStore(form, 0);
                    items = ItemsOf(form);
                }, FilePassphrase);
                Check(name + ": the user is warned that its passphrase is weak and can be guessed",
                    key != null && Saw("PROMPT", "is weak") && Seen[1].Contains("try to guess") &&
                    items[0].EndsWith(" - stored in the database"));
                Check("  it is stored as text, and without its name", Stored(key) != null &&
                    Stored(key).StartsWith("-----BEGIN AGE ENCRYPTED FILE-----\n") &&
                    Stored(key).EndsWith("-----END AGE ENCRYPTED FILE-----\n") && !Stored(key).Contains(name));
                Check("  and is what is tried when opening, not the file",
                    key.IdentitySources.Single().Kind == IdentitySourceKind.Embedded);
                Expect(1, "wrong", FilePassphrase);
                Check("  it opens the database with its passphrase", OpensWithStored(key, Stored(key)) &&
                    Saw(filePrompt, "identity file stored in this database is incorrect", filePrompt));
                Expect(2, null, FilePassphrase);
                Check("  cancelling its prompt goes back to the list", OpensWithStored(key, Stored(key)) &&
                    Saw(filePrompt, filePrompt));
            }
        }

        public static void Choosing()
        {
            var states = new List<string>();
            KeyCreationFormResult key = Create(1, form =>
            {
                void Select(int item)
                {
                    ListOf(form).SelectedIndex = item;
                    CheckBox checkBox = StoreCheckBox(form);
                    states.Add(checkBox.Checked ? "checked" : checkBox.Enabled ? "unchecked" : "disabled");
                }

                AddLines(form, RecipientOf("ssh"));
                AddFile(form, "x-protected.txt");
                AddFile(form, "other.txt");
                ClickStore(form, 1);
                Select(0);
                Select(1);
                Select(2);
            }, FilePassphrase);
            Check("the check box shows the choice for the selected recipient, if it came from an identity file",
                Stored(key) != null && states.SequenceEqual(new[] { "disabled", "checked", "unchecked" }));

            key = Create(1, form => AddFile(form, "x-protected.txt"), FilePassphrase);
            Check("unless it is chosen, a file isn't stored, but remembered on this computer",
                key != null && Stored(key) == null &&
                key.IdentitySources.Single().Equals(FromFile("x-protected.txt")));

            bool wasChecked = true;
            key = Create(1, form =>
            {
                AddFile(form, "x-protected.txt");
                AnswersNo = true;
                ClickStore(form, 0);
                wasChecked = StoreCheckBox(form).Checked;
            }, FilePassphrase);
            Check("nor if the answer to the warning is No", key != null && Stored(key) == null && !wasChecked &&
                Saw("PROMPT", "Store it in the database?"));

            key = Create(1, form =>
            {
                AddFile(form, "x-protected.txt");
                ClickStore(form, 0);
                ClickStore(form, 0);
            }, FilePassphrase);
            Check("nor if the choice is undone, which asks nothing", key != null && Stored(key) == null &&
                Saw("PROMPT", "Store it in the database?"));

            key = Create(1, form =>
            {
                AddLines(form, RecipientOf("other.txt"));
                AddFile(form, "x-protected.txt");
                ClickStore(form, 1);
                ClickControl(form, "removeRecipientButton");
            }, FilePassphrase);
            Check("nor if its recipient is removed", key != null && Stored(key) == null);

            const string strongPassphrase = "correct horse 7 battery! staple Quux-91";
            File.WriteAllBytes(PathOf("strong.txt"), Protect(Read("x.txt"), strongPassphrase));
            key = Create(1, form =>
            {
                AddFile(form, "strong.txt");
                ClickStore(form, 0);
            }, strongPassphrase);
            Check("a strong passphrase isn't called weak, but the warning is the same otherwise",
                Stored(key) != null && Saw("PROMPT", "try to guess") && !Seen[1].Contains("is weak"));
        }

        public static void Refusing()
        {
            void CheckRefused(string what, string name, string reason, params string[] promptAnswers)
            {
                bool wasChecked = true;
                KeyCreationFormResult key = Create(1, form =>
                {
                    AddFile(form, name);
                    ClickStore(form, 0);
                    wasChecked = StoreCheckBox(form).Checked;
                }, promptAnswers);
                Check("not stored: " + what, key != null && Stored(key) == null && !wasChecked &&
                    key.IdentitySources.All(source => source.Kind == IdentitySourceKind.File) &&
                    Seen.Count(text => !text.Contains("Check now") && !text.Contains("didn't open")) ==
                    promptAnswers.Length + 1 && Seen.Last().Contains(reason));
            }

            const string mustBeProtected = "Only age identity files that are protected";
            const string wrongPlugin = "a plugin that can't be stored";
            string comment = $"# Recipient: {KpTestRecipient}\n";

            CheckRefused("an unprotected identity file", "x.txt", mustBeProtected);
            CheckRefused("an unprotected post-quantum one", "pq.txt", mustBeProtected);
            CheckRefused("an SSH key", "ssh", "SSH keys can't be");
            CheckRefused("a protected SSH key", "protected-ssh", "SSH keys can't be");
            File.WriteAllText(PathOf("plugin.txt"), comment + PluginIdentityText("kptest") + "\n");
            CheckRefused("another plugin's identity", "plugin.txt", wrongPlugin);
            File.WriteAllText(PathOf("mixed.txt"), $"# Recipient: {YubiKeyRecipient}\n" + YubiKeyIdentity + "\n" +
                Read("x.txt"));
            CheckRefused("a YubiKey's identity beside an unprotected key", "mixed.txt", mustBeProtected);

            File.WriteAllBytes(PathOf("plugin-inside.txt"), Protect(comment + PluginIdentityText("kptest") + "\n" +
                Read("x.txt")));
            bool isStored = true;
            Create(1, form =>
            {
                AddFile(form, "plugin-inside.txt");
                ClickStore(form, 0);
                isStored = StoreCheckBox(form).Checked;
            }, FilePassphrase);
            Check("not stored: a protected file with another plugin's identity in it",
                !isStored && Seen.Last().Contains(wrongPlugin));

            KeePass.Program.Config.Security.MasterPassword.MinimumLength = 20;
            CheckRefused("a file whose passphrase KeePass's rules don't allow", "x-protected.txt", "isn't good enough",
                FilePassphrase);
        }

        /// <summary>
        /// Makes a database to open with the YubiKey plugin, for which <see cref="FakePlugin"/> stands in, or else with
        /// a passphrase. That plugin opens what is encrypted to its other name.
        /// </summary>
        static KeyCreationFormResult NewYubiKeyDatabase(out string stored)
        {
            stored = YubiKeyIdentity + "\n\n" + Armor(Protect(Read("x.txt"))) + "\n";
            return NewKey("kptest", "x.txt");
        }

        public static void YubiKey()
        {
            File.WriteAllText(PathOf("yubikey.txt"), "#       Serial: 12345678, Slot: 1\r\n" +
                $"#         Name: my name\r\n#    Recipient: {YubiKeyRecipient}\r\n{YubiKeyIdentity}\r\n");
            KeyCreationFormResult created = Create(1, form =>
            {
                AddFile(form, "x-protected.txt");
                ClickStore(form, 0);
                AddFile(form, "yubikey.txt");
                ClickStore(form, 1);
                ClickControl(form, "moveUpButton");
            }, FilePassphrase);
            Check("a YubiKey's identity is stored, after a warning about its serial number",
                Stored(created) != null && Saw("PROMPT", "try to guess", "Check now", "its serial number"));
            Check("  without the file's comments, and in the order of the list", Stored(created) != null &&
                Stored(created).StartsWith(YubiKeyIdentity + "\n\n-----BEGIN AGE") && !Stored(created).Contains("#"));

            File.WriteAllText(PathOf("yubikey-only.txt"), YubiKeyIdentity + "\r\n");
            created = Create(1, form =>
            {
                AddFile(form, "yubikey-only.txt");
                ClickStore(form, 0);
            }, YubiKeyRecipient);
            Check("  and it can be when its recipient had to be entered", Stored(created) == YubiKeyIdentity + "\n" &&
                Saw("PROMPT", "Check now", "its serial number"));

            created = Create(1, form =>
            {
                FileToChoose = PathOf("yubikey-only.txt");
                ClickControl(form, "addRecipientButton");
                ClickStore(form, 0);
            }, YubiKeyRecipient);
            Check("  or was added first, and then checked with the file", Stored(created) == YubiKeyIdentity + "\n" &&
                Saw("PROMPT", "Check now", "its serial number"));

            KeyCreationFormResult key = NewYubiKeyDatabase(out string stored);
            Expect(1);
            Check("the YubiKey is tried first, and then no passphrase is asked for",
                OpensWithStored(key, stored) && Saw() && FakePlugin.Starts == 1);
            Expect(1, FilePassphrase);
            FakePlugin.Mode = "confirm";
            AnswersNo = true;
            Check("skipping the YubiKey goes on to the passphrase", OpensWithStored(key, stored) &&
                Saw(insertYubiKey, filePrompt) && FakePlugin.Starts == 1);
            Expect(1);
            FakePlugin.Mode = "confirm";
            Check("  and inserting it doesn't", OpensWithStored(key, stored) && Saw(insertYubiKey));
        }

        public static void Order()
        {
            KeyCreationFormResult key = NewYubiKeyDatabase(out string stored);
            Expect(1);
            OpensWithStored(key, stored, out IReadOnlyList<IdentitySource> listed);
            Check("the list says what is stored", listed.Select(source => source.ToString()).SequenceEqual(
                new[] { "YubiKey identity stored in this database", "Identity file stored in this database" }));

            Remember(listed.Reverse().ToArray());
            Expect(1, FilePassphrase);
            Check("another order is remembered on this computer", OpensWithStored(key, stored) && Saw(filePrompt) &&
                FakePlugin.Starts == 0);

            IdentitySource yubiKey = listed[0];
            IdentitySource file = listed[1];
            Remember(FromFile("missing.txt"), file, KpTest);
            Expect(0);
            OpensWithStored(key, stored, out listed);
            Check("stored ones keep their places among others, and one that isn't remembered comes last",
                listed.SequenceEqual(new[] { FromFile("missing.txt"), file, KpTest, yubiKey }));
            Expect(0);
            OpensWithStored(key, null, out listed);
            Check("one that is remembered but no longer stored is dropped",
                listed.SequenceEqual(new[] { FromFile("missing.txt"), KpTest }));

            Remember();
            Expect(1, "first", "second");
            Check("two protected files are told apart", OpensWithStored(key,
                Armor(Protect(Read("other.txt"), "first")) + "\r\n\r\n" +
                Armor(Protect(Read("x.txt"), "second")) + "\r\n") &&
                Saw("identity file 1 stored in this database:", "identity file 2 stored in this database:"));
        }

        public static void Removing()
        {
            KeyCreationFormResult key = NewYubiKeyDatabase(out string stored);
            Remember(FromFile("missing.txt"), KpTest);
            var removable = new List<bool>();
            int left = 0;
            Expect(0);
            Shown = form =>
            {
                ListBox list = Find<ListBox>(form).First();
                Button remove = Find<Button>(form).First(button => button.Text == "&Remove");

                for (int i = 0; i < list.Items.Count; i++)
                {
                    list.SelectedIndex = i;
                    removable.Add(remove.Enabled);
                }

                list.SelectedIndex = 0;
                remove.PerformClick();
                remove.PerformClick();
                remove.PerformClick(); // Now on one that is stored, so this does nothing.
                left = list.Items.Count;
            };
            OpensWithStored(key, stored);
            Check("files and plugins can be removed from the list, but not what is stored in the database",
                removable.SequenceEqual(new[] { true, true, false, false }) && left == 2);
        }

        /// <summary>
        /// Databases that someone else has changed. Whatever they have, only a protected identity file or a YubiKey's
        /// identity may be used, and no other plugin started.
        /// </summary>
        public static void Tampered()
        {
            KeyCreationFormResult key = NewKey("kptest", "x.txt");
            string kpTestIdentity = PluginIdentityText("kptest");

            void CheckNotUsed(string what, string stored, string reason, int prompts = 0)
            {
                Expect(1, Enumerable.Repeat(FilePassphrase, prompts).ToArray());
                Check("not used: " + what, !OpensWithStored(key, stored) && FakePlugin.Starts == 0 &&
                    Seen.Count == prompts + 1 && Seen.Last().StartsWith("BOX None of these identities") &&
                    Seen.Last().Contains(reason));
            }

            const string wrongKind = "isn't of a kind that may be used";
            const string anyReason = "Problems:";

            CheckNotUsed("another plugin's identity", kpTestIdentity, wrongKind);
            CheckNotUsed("the same beside a YubiKey's", YubiKeyIdentity + "\n" + kpTestIdentity, wrongKind);
            CheckNotUsed("the same in a protected file", Armor(Protect(kpTestIdentity)), wrongKind, prompts: 1);
            CheckNotUsed("a plugin with a similar name", PluginIdentityText("yubikey-x"), wrongKind);
            CheckNotUsed("an unprotected key", Read("x.txt").Split('\n')[1], wrongKind);
            CheckNotUsed("an SSH key", Read("ssh"), anyReason);
            CheckNotUsed("a file that isn't encrypted with a passphrase", Armor(EncryptTo("x.txt", Read("x.txt"))),
                "isn't protected with a passphrase");
            CheckNotUsed("a damaged file", "-----BEGIN AGE ENCRYPTED FILE-----\n!!!\n-----END AGE ENCRYPTED FILE-----",
                anyReason);
            CheckNotUsed("a file's path", "file:" + PathOf("x.txt"), anyReason);
            CheckNotUsed("noise", "\u0001\u0002 \uFFFD\n\n\n\n\nmore", anyReason);

            Expect(1);
            Check("they don't stop an identity file on this computer", Opens(key,
                EmbeddedIdentities.Parse(Encoding.UTF8.GetBytes(kpTestIdentity)).Append(FromFile("x.txt")).ToArray()) &&
                Saw() && FakePlugin.Starts == 0);
            Expect(0);
            OpensWithStored(key, YubiKeyIdentity);
            Check("until OK is clicked, not even the YubiKey's plugin is started", FakePlugin.Starts == 0);
            Check("nothing is listed if nothing is stored", new[] { null, string.Empty, "\n\r\n\n" }.All(stored =>
                EmbeddedIdentities.Parse(stored == null ? null : Encoding.UTF8.GetBytes(stored)).Count == 0));
        }
    }
}
