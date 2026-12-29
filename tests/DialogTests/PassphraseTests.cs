using KeePass.UI;
using KeePassagePlugin;
using KeePassagePlugin.Forms;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Security;
using KeePassLib.Serialization;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Windows.Forms;
using static DialogTests.Driver;
using static DialogTests.Results;

namespace DialogTests
{
    /// <summary>The dialogs that create a master key with a passphrase, and open a database with it.</summary>
    static class PassphraseTests
    {
        const string passphrase = "correct horse \u00E9 battery staple 42!";

        /// <summary>The folder for the test's files.</summary>
        public static string Folder { get; set; }

        /// <summary>The database that is supposedly being opened or created. There is no such file.</summary>
        static IOConnectionInfo Database => IOConnectionInfo.FromPath(Path.Combine(Folder, "test.kdbx"));

        static void SetPassphrase(Form form, string field, string text)
        {
            SecureTextBoxEx textBox = (SecureTextBoxEx)form.GetType()
                .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
            textBox.TextEx = new ProtectedString(true, text);
        }

        /// <summary>Tries passphrases, in turn, in the dialog that creates a master key.</summary>
        static KeyCreationFormResult CreateWith(params string[] passphrases)
        {
            var remaining = new Queue<string>(passphrases);
            Expect(passphrases.Length);
            BeforeOk = form =>
            {
                string next = remaining.Dequeue();
                SetPassphrase(form, "passphraseSecureTextBox", next);
                SetPassphrase(form, "confirmPasphraseSecureTextBox", next);
            };
            return KeyCreationForm.ShowDialogTyped(Database, new KeyCreationFormResultProvider());
        }

        /// <summary>Tries passphrases, in turn, in the dialog that opens a database with one.</summary>
        static bool OpensWith(byte[] encryptedKey, byte[] masterKey, params string[] passphrases)
        {
            var remaining = new Queue<string>(passphrases);
            Expect(passphrases.Length);
            BeforeOk = form => SetPassphrase(form, "passphraseSecureTextBox", remaining.Dequeue());
            byte[] opened = KeyPromptForm.ShowDialogTyped(Database, new KeyPromptFormResultProvider(encryptedKey))
                ?.MasterKey;
            return opened != null && opened.SequenceEqual(masterKey);
        }

        public static void Creating()
        {
            KeyCreationFormResult key = CreateWith(passphrase);
            Check("a good passphrase creates a key without a question", key != null && Saw());
            Check("  a wrong one is called incorrect, and the right one then opens the database",
                OpensWith(key.EncryptedMasterKey, key.MasterKey, "wrong", passphrase) &&
                Saw("BOX The passphrase is incorrect."));

            byte[] damaged = (byte[])key.EncryptedMasterKey.Clone();
            damaged[damaged.Length - 1] ^= 1;
            Check("  a damaged key.age isn't called an incorrect passphrase",
                !OpensWith(damaged, key.MasterKey, passphrase) && Seen.Count == 1 && !Seen[0].Contains("incorrect"));
        }

        public static void Title()
        {
            string title = null;
            Expect(0);
            Shown = form => title = form.Text;
            KeyCreationForm.ShowDialogTyped(Database, new KeyCreationFormResultProvider());
            Check("the dialog that creates a key shows the database's path", title.EndsWith(" - " + Database.Path));
        }

        public static void Refused()
        {
            Check("an empty passphrase is refused", CreateWith(string.Empty) == null &&
                Saw("BOX The passphrase can't be empty."));
            Check("  and the dialog stays open for another", CreateWith(string.Empty, passphrase) != null &&
                Saw("BOX The passphrase can't be empty."));
        }

        public static void NoAgeKey()
        {
            PwDatabase database = new PwDatabase();
            CompositeKey password = new CompositeKey();
            password.AddUserKey(new KcpPassword("p"));
            IOConnectionInfo file = IOConnectionInfo.FromPath(Path.Combine(Folder, "password.kdbx"));
            database.New(file, password);
            database.Save(null);
            database.Close();

            Expect(1);
            // Without its constructor, which needs KeePass.
            var provider = (KeePassageProvider)FormatterServices.GetUninitializedObject(typeof(KeePassageProvider));
            byte[] key = provider.GetKey(new KeyProviderQueryContext(file, false, false));
            Check("a database without an age key: the user is told", key == null &&
                Saw("does not contain an age-encrypted key"));
        }
    }
}
