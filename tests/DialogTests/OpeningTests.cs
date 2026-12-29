using AgeSharp;
using KeePassagePlugin;
using KeePassagePlugin.Forms;
using KeePassLib.Serialization;
using System;
using System.Linq;
using System.Windows.Forms;
using static DialogTests.Driver;
using static DialogTests.Results;
using static DialogTests.TestFiles;

namespace DialogTests
{
    /// <summary>The dialog that asks for identities when a database is opened.</summary>
    static class OpeningTests
    {
        const string noMatch = "BOX None of these identities";

        /// <summary>The database that is supposedly being opened or created. There is no such file.</summary>
        public static IOConnectionInfo Database => IOConnectionInfo.FromPath(PathOf("test.kdbx"));

        public static IdentitySource FromFile(string name)
        {
            return IdentitySource.FromFile(PathOf(name));
        }

        /// <summary>Opens a database with the dialog. Returns whether that gave its master key.</summary>
        public static bool Opens(KeyCreationFormResult key, params IdentitySource[] sources)
        {
            byte[] masterKey = IdentitiesPromptForm.ShowDialogTyped(Database,
                new KeyPromptFormResultProvider(key.EncryptedMasterKey), sources, out _)?.MasterKey;

            if (masterKey != null && !masterKey.SequenceEqual(key.MasterKey))
            {
                throw new InvalidOperationException("The dialog returned a wrong master key.");
            }

            return masterKey != null;
        }

        public static void SshKeys()
        {
            foreach (string name in new[] { "ssh", "rsa" })
            {
                KeyCreationFormResult plain = NewKey(name);
                Expect(1);
                Check(name + ": opens without a prompt", Opens(plain, FromFile(name)) && Saw());

                KeyCreationFormResult secret = NewKey("protected-" + name);
                Expect(1, SshPassphrase);
                Check(name + ", protected: opens after one passphrase prompt",
                    Opens(secret, FromFile("protected-" + name)) && Saw("PROMPT Enter the passphrase for the SSH key"));
            }

            KeyCreationFormResult key = NewKey("protected-ssh");
            Expect(1, "wrong", SshPassphrase);
            Check("a wrong passphrase is called incorrect, and asked for again",
                Opens(key, FromFile("protected-ssh")) && Saw("PROMPT", "is incorrect", "PROMPT"));
            Expect(1, (string)null);
            Check("cancelling the prompt is silent", !Opens(key, FromFile("protected-ssh")) && Saw("PROMPT"));
            Expect(1);
            Check("no prompt if the database isn't for that key",
                !Opens(NewKey("x.txt"), FromFile("protected-ssh")) && Saw(noMatch));
            Expect(1);
            Check("no prompt if an earlier identity opens it",
                Opens(NewKey("protected-ssh", "x.txt"), FromFile("x.txt"), FromFile("protected-ssh")) && Saw());
        }

        public static void IdentityFiles()
        {
            KeyCreationFormResult key = NewKey("x.txt");

            foreach (string name in new[] { "x-protected.txt", "x-protected-armored.txt" })
            {
                Expect(1, FilePassphrase);
                Check(name + " opens after one passphrase prompt",
                    Opens(key, FromFile(name)) && Saw("PROMPT Enter the passphrase for the identity file"));
            }

            Expect(1, "wrong", FilePassphrase);
            Check("a wrong passphrase is called incorrect, and asked for again",
                Opens(key, FromFile("x-protected.txt")) && Saw("PROMPT", "is incorrect", "PROMPT"));
            Expect(1, (string)null);
            Check("cancelling the prompt is silent", !Opens(key, FromFile("x-protected.txt")) && Saw("PROMPT"));
            Expect(1, FilePassphrase);
            Check("the right passphrase for a file with the wrong key isn't called incorrect",
                !Opens(NewKey("pq.txt"), FromFile("x-protected.txt")) && Saw("PROMPT", noMatch));
            Expect(1, FilePassphrase);
            Check("a file that is encrypted, but not with a passphrase, is explained",
                !Opens(key, FromFile("x-to-recipient.txt")) && Saw("PROMPT", "not with a passphrase"));
            Expect(1);
            Check("empty and missing files don't stop a later one",
                Opens(key, FromFile("empty.txt"), FromFile("missing.txt"), FromFile("x.txt")) && Saw());
            Expect(1);
            Check("an empty file on its own is explained",
                !Opens(key, FromFile("empty.txt")) && Saw(noMatch) && Seen[0].Contains("no identities"));
            Expect(1);
            Check("a post-quantum key opens", Opens(NewKey("pq.txt"), FromFile("pq.txt")) && Saw());
        }
    }
}
