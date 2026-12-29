using KeePassagePlugin;
using KeePassagePlugin.Forms;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using static DialogTests.Driver;
using static DialogTests.OpeningTests;
using static DialogTests.Results;
using static DialogTests.TestFiles;

namespace DialogTests
{
    /// <summary>The dialog that creates a master key.</summary>
    static class CreatingTests
    {
        /// <summary>
        /// Creates a master key with the dialog, clicking OK that often at most. Returns null if it was cancelled.
        /// </summary>
        /// <param name="okClicks">See <see cref="Expect"/>.</param>
        /// <param name="fillIn">Fills in the dialog.</param>
        /// <param name="promptAnswers">See <see cref="Expect"/>.</param>
        public static KeyCreationFormResult Create(int okClicks, Action<Form> fillIn, params string[] promptAnswers)
        {
            Expect(okClicks, promptAnswers);
            Shown = fillIn;
            return KeyCreationForm.ShowDialogTyped(Database, new KeyCreationFormResultProvider());
        }

        /// <summary>Returns one of the dialog's controls.</summary>
        public static T Get<T>(Form form, string name) where T : Control
        {
            return (T)typeof(KeyCreationForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(form);
        }

        /// <summary>Clicks a button or check box. Unlike PerformClick, this waits for prompts.</summary>
        public static void ClickControl(Form form, string name)
        {
            Control control = Get<Control>(form, name);

            if (!control.Enabled)
            {
                throw new InvalidOperationException(name + " is disabled.");
            }

            control.GetType().GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic, null,
                new[] { typeof(EventArgs) }, null).Invoke(control, new object[] { EventArgs.Empty });
        }

        public static void AddFile(Form form, string name)
        {
            FileToChoose = PathOf(name);
            ClickControl(form, "addIdentityFileButton");
        }

        /// <summary>Adds a plugin by name. The name is the next answer to a prompt.</summary>
        public static void AddPlugin(Form form)
        {
            ClickControl(form, "addPluginButton");
        }

        /// <summary>Adds recipients as pasted ones are.</summary>
        public static void AddLines(Form form, string lines)
        {
            typeof(KeyCreationForm).GetMethod("AddRecipientLines", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(form, new object[] { lines, null });
        }

        public static ListBox ListOf(Form form)
        {
            return Get<ListBox>(form, "recipientsListBox");
        }

        /// <summary>Returns the texts of the recipients in the list.</summary>
        public static List<string> ItemsOf(Form form)
        {
            return ListOf(form).Items.Cast<object>().Select(item => item.ToString()).ToList();
        }

        /// <summary>Returns the texts in the list after the dialog is filled in, and then cancels it.</summary>
        static List<string> ItemsAfter(Action<Form> fillIn, params string[] promptAnswers)
        {
            List<string> items = null;
            Create(0, form =>
            {
                fillIn(form);
                items = ItemsOf(form);
            }, promptAnswers);
            return items;
        }

        public static void Recipients()
        {
            KeyCreationFormResult key = Create(1, form =>
            {
                AddFile(form, "protected-ssh");
                AddFile(form, "protected-ssh");
            });
            Check("a protected SSH key is added without a prompt, and remembered for opening, once",
                key != null && Saw() && key.IdentitySources.Single().Equals(FromFile("protected-ssh")));
            Expect(1, SshPassphrase);
            Check("  and opens the database", key != null && Opens(key, FromFile("protected-ssh")) && Saw("PROMPT"));

            string otherFolder = Directory.CreateDirectory(PathOf("other")).FullName;
            File.Copy(PathOf("ssh"), Path.Combine(otherFolder, "protected-ssh"));
            Check("a different key in a file of the same name isn't taken for the same", ItemsAfter(form =>
            {
                AddFile(form, "protected-ssh");
                AddFile(form, Path.Combine("other", "protected-ssh"));
            }).Count == 2);

            string x = RecipientOf("x.txt");
            List<string> items = ItemsAfter(form =>
            {
                AddFile(form, "x.txt");
                AddFile(form, "pq.txt");
                AddFile(form, "rsa");
            });
            Check("each file is described", Saw() && items.Count == 3 && items[0] == x + " (from x.txt)" &&
                items[1].StartsWith("age1pq1") && items[2] == "SSH RSA public key (from rsa)");

            items = ItemsAfter(form => AddFile(form, "x-protected.txt"), FilePassphrase);
            Check("a protected identity file asks for its passphrase, as its public keys are inside",
                items.Single().StartsWith(x) && Saw("PROMPT Enter the passphrase for the identity file"));

            string ssh = RecipientOf("ssh");
            items = ItemsAfter(form => AddLines(form, $"# comment\r\n\r\n{x}\r\n{ssh}\r\n{x}\nnonsense\n"));
            Check("pasted lines: one that is there twice is added once, and a bad one is named",
                items.SequenceEqual(new[] { x, ssh }) && Saw("aren't valid age recipients: nonsense"));
        }

        /// <summary>Identity files of plugins, whose recipients can't be derived from their identities.</summary>
        public static void PluginFiles()
        {
            const string prompt = "but not its recipient";
            const string invalid = "BOX That isn't a valid recipient";
            string identity = PluginIdentityText("kptest");
            string x = RecipientOf("x.txt");
            string[] expected = { KpTestRecipient + " (from plugin.txt)" };
            List<string> items = null;

            KeyCreationFormResult CreateFrom(string file, params string[] promptAnswers)
            {
                File.WriteAllText(PathOf("plugin.txt"), file);
                items = null;
                return Create(1, form =>
                {
                    AddFile(form, "plugin.txt");
                    items = ItemsOf(form);
                }, promptAnswers);
            }

            foreach (string line in new[] { "#    Recipient: " + KpTestRecipient, KpTestRecipient })
            {
                KeyCreationFormResult listed = CreateFrom($"{line}\r\n{identity}\r\n");
                Check($"a recipient is read from the line \"{line}\"", listed != null &&
                    items.SequenceEqual(expected) && Saw());
                Expect(1);
                Check("  and the file opens the database", listed != null &&
                    Opens(listed, FromFile("plugin.txt")) && Saw());
            }

            KeyCreationFormResult key = CreateFrom(identity + "\n", KpTestRecipient);
            Check("a recipient that the file doesn't list is asked for", key != null &&
                items.SequenceEqual(expected) && Saw(prompt) &&
                key.IdentitySources.Single().Equals(FromFile("plugin.txt")));
            key = CreateFrom(identity + "\n", "#    Recipient: " + KpTestRecipient);
            Check("  the whole comment can be entered too", key != null && items.SequenceEqual(expected));
            CreateFrom(identity + "\n", string.Empty, identity, KpTestRecipient + "x", KpTestRecipient);
            Check("  what isn't a recipient is refused, and asked for again", items.SequenceEqual(expected) &&
                Saw(prompt, invalid, prompt, invalid, prompt, invalid, prompt));
            key = CreateFrom(identity + "\n", (string)null);
            Check("  cancelling adds nothing", key == null && items.Count == 0 &&
                Saw(prompt, "Add at least one recipient"));
            CreateFrom($"# Recipient: {KpTestRecipient}x\n{identity}\n", KpTestRecipient);
            Check("  and a damaged one in the file is asked for", items.SequenceEqual(expected) && Saw(prompt));

            File.WriteAllText(PathOf("plugin.txt"), $"{KpTestRecipient}\n{identity}\n{identity}\n");
            items = ItemsAfter(form => AddFile(form, "plugin.txt"), x);
            Check("only the recipients that are missing are asked for", items.Count == 2 && Saw(prompt));

            File.WriteAllBytes(PathOf("plugin-protected.txt"),
                Protect($"# Recipient: {KpTestRecipient}\n{identity}\n"));
            items = ItemsAfter(form => AddFile(form, "plugin-protected.txt"), FilePassphrase);
            Check("the comment is found in a protected file too", items.Count == 1 &&
                Saw("PROMPT Enter the passphrase"));

            File.WriteAllText(PathOf("no-plugin.txt"), x + "\n" + Read("x.txt"));
            items = ItemsAfter(form => AddFile(form, "no-plugin.txt"));
            Check("without a plugin's identity, a recipient in the file is still an error", items.Count == 0 &&
                Saw("this is a recipient"));
        }

        public static void Plugins()
        {
            List<string> items = null;
            KeyCreationFormResult key = Create(1, form =>
            {
                AddPlugin(form);
                AddPlugin(form);
                items = ItemsOf(form);
            }, "age-plugin-kptest", "KpTest");
            Check("a plugin added twice, however it is written, is there once",
                key != null && items.SequenceEqual(new[] { "Plugin: age-plugin-kptest" }));
            Expect(1);
            Check("  and opens the database by its name", key != null && Opens(key, KpTest));

            Create(0, AddPlugin, "bad/name");
            Check("an invalid plugin name is refused", Saw("PROMPT", "BOX Plugin names may only contain letters"));

            key = Create(1, form =>
            {
                AddPlugin(form);
                FakePlugin.Mode = "secret";
            }, "kptest", null);
            Check("cancelling a plugin's prompt is silent", key == null &&
                Saw("PROMPT Plugin name", "PROMPT Enter PIN"));

            key = Create(2, form =>
            {
                AddPlugin(form);
                FakePlugin.Mode = "secret-quiet";
            }, "kptest", null, "1234");
            Check("  and OK then asks again", key != null &&
                Saw("PROMPT Plugin name", "PROMPT Enter PIN", "PROMPT Enter PIN"));

            key = Create(1, form =>
            {
                AddPlugin(form);
                FakePlugin.Mode = "error";
            }, "kptest");
            Check("a plugin's error is shown", key == null && Saw("PROMPT Plugin name", "no token inserted"));

            string x = RecipientOf("x.txt");
            var buttonStates = new List<string>();
            items = ItemsAfter(form =>
            {
                void NoteButtons()
                {
                    buttonStates.Add((Get<Button>(form, "moveUpButton").Enabled ? "up" : string.Empty) +
                        (Get<Button>(form, "moveDownButton").Enabled ? "down" : string.Empty));
                }

                AddLines(form, string.Join("\n", x, RecipientOf("ssh"), RecipientOf("other.txt")));
                ListOf(form).SelectedIndex = 0;
                NoteButtons();
                ClickControl(form, "moveDownButton");
                NoteButtons();
                ClickControl(form, "moveDownButton");
                NoteButtons();
            });
            Check("Move Up and Move Down", items[2] == x &&
                buttonStates.SequenceEqual(new[] { "down", "updown", "up" }));
        }
    }
}
