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

        /// <summary>The order of the recipients, which is that of the identity files when opening the database.</summary>
        public static void Order()
        {
            string x = RecipientOf("x.txt");
            var buttonStates = new List<string>();
            List<string> items = ItemsAfter(form =>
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
