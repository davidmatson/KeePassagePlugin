using KeePass.DataExchange;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using static SaveTests.Databases;
using static SaveTests.KeePassage;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>File > Export, whose copy can keep the database's master key or have one of its own.</summary>
    static class ExportingTests
    {
        public static Action[] All => new Action[]
        {
            AfterImporting, OthersAfterImporting, CopyWithNewKey, OthersWithNewKey, RealDialogs,
        };

        /// <summary>Imports with KeePass's own trigger action, which updates its window as the menu does.</summary>
        static void ImportAnother(PwDatabase database, string name)
        {
            AgeKey key = new AgeKey();
            string path = Write(name + "-imported", key, 9);
            KeyFile(name + "-imported", key.MasterKey);
            uint entries = database.RootGroup.GetEntriesCount(true);

            Assembly keePass = typeof(KeePass.Program).Assembly;
            Type actionType = keePass.GetType("KeePass.Ecas.EcasAction");
            object action = Activator.CreateInstance(actionType, true);
            actionType.GetProperty("Parameters").SetValue(action, new List<string>
            {
                path, Format, ((uint)PwMergeMethod.CreateNewUuids).ToString(), string.Empty,
                Path.ChangeExtension(path, ".key"), string.Empty,
            });
            keePass.GetType("KeePass.Ecas.EcasDefaultActionProvider").GetMethod("ImportIntoCurrentDatabase", AnyMember)
                .Invoke(null, new[] { action, null });

            if (database.RootGroup.GetEntriesCount(true) <= entries)
            {
                throw new InvalidOperationException("Nothing was imported, so this tests nothing.");
            }
        }

        static void AfterImporting()
        {
            AgeKey key = new AgeKey();
            string path = Write("age", key);
            byte[] before = File.ReadAllBytes(path);
            PwDatabase database = Open(path, key.CompositeKey);
            Check("export: the copy opens with age", key.Opens(Export(database, "age-copy1")));
            ImportAnother(database, "age1");
            Check("  and after an import that isn't saved", key.Opens(Export(database, "age-copy2")));
            ImportAnother(database, "age2");
            Check("  and after another", key.Opens(Export(database, "age-copy3")));
            Check("  the database's own file is untouched, and it still has unsaved changes",
                database.Modified && File.ReadAllBytes(path).SequenceEqual(before));
            Check("  and saving it then works", Save(database) && key.Opens(path) && key.IsIn(path));
        }

        static void OthersAfterImporting()
        {
            PwDatabase database = Open(Write("password", Password()), Password());
            ImportAnother(database, "password");
            Check("password database, import, export: the copy has no key.age",
                OpensWithoutAge(Export(database, "password-copy"), Password()));

            AgeKey key = new AgeKey();
            database = Open(Write("decrypted", key), KeyFile("decrypted", key.MasterKey));
            ImportAnother(database, "decrypted");
            Check("opened with the decrypted key.age as a key file, import, export: the copy opens with age",
                key.Opens(Export(database, "decrypted-copy")));
        }

        static void CopyWithNewKey()
        {
            AgeKey key = new AgeKey();
            string path = Write("own", key);
            byte[] before = File.ReadAllBytes(path);
            string copy = PathOf("own-copy");
            PwDatabase database = Open(path, key.CompositeKey);
            AgeKey copyKey = AgeKey.CreatePending(copy);
            ExportWithKey(database, copyKey, copy);
            Check("export with a new age key for the copy: only that opens the copy",
                copyKey.Opens(copy) && !key.Opens(copy) && PendingKeys.Count == 0);
            Check("  the database's file is untouched, and the Tools menu still exports its own key.age",
                File.ReadAllBytes(path).SequenceEqual(before) && key.IsExportedFor(database));
            Check("  another export, with the current key, opens with that", key.Opens(Export(database, "own-again")));
            Check("  and the database is saved with its own key.age", Save(database) && key.Opens(path) &&
                key.IsIn(path));

            CompositeKey ownKey = database.MasterKey;
            database.MasterKey = AgeKey.CreatePending(copy).CompositeKey;

            using (IOConnection.OpenWrite(IOConnectionInfo.FromPath(copy)))
            {
            }

            database.MasterKey = ownKey;
            Check("  also if it is saved before KeePass has updated its window", Save(database) && key.Opens(path));
        }

        static void OthersWithNewKey()
        {
            string path = Write("other", Password());
            string copy = PathOf("other-copy");
            PwDatabase database = Open(path, Password());
            AgeKey copyKey = AgeKey.CreatePending(copy);
            ExportWithKey(database, copyKey, copy);
            Check("password database, exported with a new age key: the copy opens with that", copyKey.Opens(copy));
            Check("  and the database gets no key.age, whether exported or saved",
                OpensWithoutAge(Export(database, "other-again"), Password()) && Save(database) &&
                OpensWithoutAge(path, Password()));

            CompositeKey keyFile = KeyFile("other");
            path = Write("other-key-file", keyFile);
            copy = PathOf("other-key-file-copy");
            database = Open(path, keyFile);
            copyKey = AgeKey.CreatePending(copy);
            ExportWithKey(database, copyKey, copy);
            Check("and so for a key file database", copyKey.Opens(copy) && Save(database) &&
                OpensWithoutAge(path, keyFile));
        }

        static void RealDialogs()
        {
            // KeePass's own export code and dialogs: the current password, and then a new key from the plugin's dialog.
            string path = Write("dialogs", Password());
            string copy = PathOf("dialogs-copy");
            PwDatabase database = Open(path, Password());
            AgeKey identityKey = new AgeKey();
            string recipient = identityKey.Identity.Recipient.ToString();
            string identityFile = PathOf("dialogs") + ".txt";
            File.WriteAllText(identityFile, identityKey.Identity.ToSecretString() + "\n");
            var used = new List<string>();
            Timer timer = new Timer { Interval = 200 };
            timer.Tick += (s, e) => UseDialog(recipient, identityFile, used);
            timer.Start();
            bool exported;

            try
            {
                PwExportInfo info = new PwExportInfo(database.RootGroup, database);
                typeof(PwExportInfo).GetProperty("ExportMasterKeySpec", AnyMember).SetValue(info, true);
                exported = ExportUtil.Export(info, Format, IOConnectionInfo.FromPath(copy));
            }
            finally
            {
                timer.Stop();
            }

            UpdateWindow(isModified: false);
            Check("through KeePass's real dialogs: the copy opens with its new age key", exported && used.SequenceEqual(
                new[] { "KeePass.Forms.KeyPromptForm", "KeePass.Forms.KeyCreationForm",
                    "KeePassagePlugin.Forms.KeyCreationForm" }) &&
                identityKey.Opens(copy) && PendingKeys.Count == 0);
            Check("  and the database keeps its password, with no key.age",
                Save(database) && OpensWithoutAge(path, Password()));
        }

        /// <summary>Fills in the dialog on top, if it is a new one, and clicks OK.</summary>
        static void UseDialog(string recipient, string identityFile, List<string> used)
        {
            Form form = Application.OpenForms.Cast<Form>()
                .LastOrDefault(f => f.Visible && f.GetType().Name.StartsWith("Key"));
            string name = form?.GetType().FullName;

            if (form == null || used.Contains(name))
            {
                return;
            }

            used.Add(name);
            string okButton = "m_btnOK";

            switch (name)
            {
                case "KeePass.Forms.KeyPromptForm":
                    ((CheckBox)GetField(form, "m_cbPassword")).Checked = true;
                    ((SecureTextBoxEx)GetField(form, "m_tbPassword")).TextEx = new ProtectedString(true, "p");
                    break;
                case "KeePass.Forms.KeyCreationForm":
                    ((CheckBox)GetField(form, "m_cbExpert")).Checked = true;
                    ((CheckBox)GetField(form, "m_cbPassword")).Checked = false;
                    ((CheckBox)GetField(form, "m_cbKeyFile")).Checked = true;
                    ComboBox comboBox = (ComboBox)GetField(form, "m_cmbKeyFile");
                    comboBox.SelectedItem = comboBox.Items.Cast<object>().Single(item => item.ToString() == "age");
                    break;
                case "KeePassagePlugin.Forms.KeyCreationForm":
                    ((RadioButton)GetField(form, "recipientsRadioButton")).Checked = true;
                    object added = form.GetType().GetMethod("AddRecipientLines", AnyMember)
                        .Invoke(form, new object[] { recipient, null });
                    // Without this, the dialog warns that the user could be locked out.
                    form.GetType().GetMethod("TryCheck", AnyMember)
                        .Invoke(form, new[] { ((System.Collections.IEnumerable)added).Cast<object>().Single(),
                            identityFile });
                    okButton = "okButton";
                    break;
            }

            ((Button)GetField(form, okButton)).PerformClick();
        }
    }
}
