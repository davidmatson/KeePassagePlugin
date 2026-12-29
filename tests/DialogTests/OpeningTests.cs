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
        public const string Waited = "MESSAGE Waiting for age-plugin-kptest";
        const string noMatch = "BOX None of these identities";

        /// <summary>The database that is supposedly being opened or created. There is no such file.</summary>
        public static IOConnectionInfo Database => IOConnectionInfo.FromPath(PathOf("test.kdbx"));

        public static IdentitySource FromFile(string name)
        {
            return IdentitySource.FromFile(PathOf(name));
        }

        public static IdentitySource KpTest => IdentitySource.FromPlugin("kptest");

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

        public static void Plugins()
        {
            KeyCreationFormResult key = NewKey("kptest");

            foreach (string mode in new[] { "secret", "public" })
            {
                Expect(1, "h\u00E9llo");
                FakePlugin.Mode = mode;
                Check(mode + ": what the user enters reaches the plugin",
                    Opens(key, KpTest) && Saw("PROMPT Enter PIN") && FakePlugin.Log.Contains("answer ok h\u00E9llo"));
            }

            foreach (string mode in new[] { "secret", "secret-quiet", "secret-again", "public" })
            {
                Expect(1, (string)null);
                FakePlugin.Mode = mode;
                Check(mode + ": cancelling its prompt is silent, and tries nothing else",
                    !Opens(key, KpTest, KpTest, FromFile("x.txt")) && Saw("PROMPT Enter PIN") &&
                    FakePlugin.Starts == 1);
            }

            Expect(2, null, "1234");
            FakePlugin.Mode = "secret";
            Check("after cancelling, OK asks again and opens", Opens(key, KpTest) && Saw("PROMPT", "PROMPT"));
            Expect(1);
            FakePlugin.Mode = "error";
            Check("a plugin's error is shown", !Opens(key, KpTest) && Saw(noMatch) &&
                Seen[0].Contains("no token inserted"));
            Expect(1);
            FakePlugin.Mode = "error";
            Check("a plugin's error doesn't stop a later identity",
                Opens(NewKey("x.txt"), KpTest, FromFile("x.txt")) && Saw() && FakePlugin.Starts == 1);
            Expect(1);
            Check("nor does a plugin that isn't installed",
                Opens(NewKey("x.txt"), IdentitySource.FromPlugin("no-such-plugin"), FromFile("x.txt")) && Saw());
        }

        /// <summary>A plugin that can't decrypt, such as with a YubiKey that wasn't touched in time.</summary>
        public static void TryingAgain()
        {
            const string failed = "BOX plugin stanza error: can't decrypt";
            const string pin = "PROMPT Enter PIN";
            KeyCreationFormResult key = NewKey("kptest");

            // How the plugin behaves the first time, and once the user has chosen to try again.
            bool OpensAfter(string first, string second, params string[] answers)
            {
                Expect(1, answers);
                FakePlugin.Mode = first;
                AfterBox = text => FakePlugin.Mode = second;
                return Opens(key, KpTest);
            }

            Check("if a plugin can't decrypt, it can be tried again, with the same PIN",
                OpensAfter("secret-fail", "secret", "1234") && Saw(pin, failed) && Seen[1].Contains("NFC reader") &&
                FakePlugin.Starts == 2 && FakePlugin.Log.Count(line => line == "answer ok 1234") == 2);
            Check("  also if that was entered after one that was too short",
                OpensAfter("secret-short-fail", "secret", "1", "1234") &&
                Saw(pin, "PROMPT PIN was too short", failed) && FakePlugin.Log.Last() == "answer ok 1234");
            Check("  if the plugin then asks again, so is the user",
                OpensAfter("secret-fail", "secret-short", "1234", "5678") &&
                Saw(pin, failed, "PROMPT PIN was too short") && FakePlugin.Log.Last() == "answer ok 5678");
            Check("  and any other error then ends it",
                !OpensAfter("secret-fail", "error", "1234") && Saw(pin, failed, noMatch) && FakePlugin.Starts == 2);

            Expect(1, "1234");
            FakePlugin.Mode = "secret-fail";
            int failures = 0;
            AfterBox = text => FakePlugin.Mode = ++failures < 3 ? "secret-fail" : "secret";
            Check("it can be tried again more than once",
                Opens(key, KpTest) && Saw(pin, failed, failed, failed) && FakePlugin.Starts == 4);

            Expect(2, "1234", "5678");
            FakePlugin.Mode = "secret-fail";
            AnswersNo = true;
            BeforeOk = form => FakePlugin.Mode = Seen.Count == 0 ? "secret-fail" : "secret";
            Check("on No, it isn't, and the PIN is asked for again the next time",
                Opens(key, KpTest) && Saw(pin, failed, noMatch, pin) && FakePlugin.Starts == 2 &&
                FakePlugin.Log.Last() == "answer ok 5678");

            Expect(1, "1234");
            FakePlugin.Mode = "secret-fail";
            AnswersNo = true;
            Check("  and a later identity is tried", Opens(NewKey("kptest", "x.txt"), KpTest, FromFile("x.txt")) &&
                Saw(pin, failed));
        }

        public static void PluginRunsOnce()
        {
            string file = PathOf("plugin-protected.txt");
            System.IO.File.WriteAllBytes(file, Protect(PluginIdentityText("kptest") + "\n"));
            KeyCreationFormResult key = NewKey("other.txt", "ssh", "kptest");
            Expect(1, FilePassphrase);
            Check("a plugin in a protected identity file runs once, not for each of the database's recipients",
                Opens(key, IdentitySource.FromFile(file)) && FakePlugin.Starts == 1);
        }

        public static void Waiting()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Expect(1);
            FakePlugin.Mode = "slow";
            Check("a slow plugin: the user is told that it is waiting", Opens(key, KpTest) && Saw(Waited));
            Check("  but no longer once it is done", !Application.OpenForms.Cast<Form>().Any(form => form.Visible));
        }

        public static void BusyDialog()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Expect(1);
            FakePlugin.Mode = "slow";
            int attempts = 0;
            bool wasIgnored = true;
            Timer timer = new Timer { Interval = 300 };
            timer.Tick += (s, e) =>
            {
                Form form = Application.OpenForms.OfType<IdentitiesPromptForm>().FirstOrDefault();

                if (form == null || FakePlugin.Starts == 0)
                {
                    return;
                }

                attempts++;
                Native.Click(Find<Button>(form).First(button => button.Text == "&Remove"));
                Native.Press(form, Keys.Escape);
                Application.DoEvents();
                wasIgnored &= Find<ListBox>(form).First().Items.Count == 1;
            };
            timer.Start();
            bool opened = Opens(key, KpTest);
            timer.Stop();
            Check("clicks and keys are ignored while a plugin runs", opened && attempts > 0 && wasIgnored);
        }

        public static void PluginMessage()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Expect(1);
            FakePlugin.Mode = "msg-slow";
            Check("a plugin's own message isn't replaced by the one that it is waiting",
                Opens(key, KpTest) && Saw("MESSAGE please touch your token"));
        }
    }
}
