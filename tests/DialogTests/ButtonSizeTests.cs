using KeePassagePlugin;
using KeePassagePlugin.Forms;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using static DialogTests.CreatingTests;
using static DialogTests.Driver;
using static DialogTests.OpeningTests;
using static DialogTests.Results;
using static DialogTests.TestFiles;

namespace DialogTests
{
    /// <summary>
    /// Whether the windows have room for what is in them, at this display's scaling. At 100%, the buttons fit even in a
    /// window that isn't scaled, so this finds that only on a display with a higher scaling.
    /// </summary>
    static class ButtonSizeTests
    {
        static int windows;

        static void CheckFit(string window, Form form)
        {
            windows++;
            List<Button> buttons = form == null ? new List<Button>() : Find<Button>(form).ToList();
            string[] tooSmall = buttons.Where(button =>
            {
                Size needed = button.GetPreferredSize(Size.Empty);
                return needed.Width > button.Width || needed.Height > button.Height;
            }).Select(button => button.Text).ToArray();
            Rectangle inside = form == null ? Rectangle.Empty : form.ClientRectangle;
            inside.Inflate(-10, -10);
            bool isPadded = form != null && form.Controls.Cast<Control>().Where(control => control is TableLayoutPanel)
                .All(control => inside.Contains(control.Bounds));
            Check(window + ": there is a margin around what is in it", isPadded);
            bool overlap = buttons.Any(a => buttons.Any(b => a != b && a.Parent == b.Parent &&
                a.Bounds.IntersectsWith(b.Bounds)));
            Check($"{window}: the buttons fit their texts" +
                (tooSmall.Length > 0 ? ", but not " + string.Join(", ", tooSmall) : string.Empty) +
                (overlap ? ", but overlap" : string.Empty), buttons.Count > 0 && tooSmall.Length == 0 && !overlap);
        }

        public static void Fit()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Expect(0);
            Shown = form => CheckFit("opening with identities", form);
            Opens(key, KpTest);

            Expect(0);
            Shown = form => CheckFit("opening with a passphrase", form);
            KeyPromptForm.ShowDialogTyped(Database, new KeyPromptFormResultProvider(key.EncryptedMasterKey));

            Create(0, form => CheckFit("creating", form));

            foreach (bool multiline in new[] { false, true })
            {
                Expect(0);
                BeforeAnswer = form => CheckFit(multiline ? "a prompt for several lines" : "a prompt for one line",
                    form);
                TextInputForm.Ask(null, "Title", "Prompt", multiline);
            }

            bool wasChecked = false;
            Expect(1);
            FakePlugin.Mode = "msg-slow";
            WhileMessage = form =>
            {
                if (!wasChecked)
                {
                    wasChecked = true;
                    CheckFit("a plugin's message", form);
                }
            };
            Opens(key, KpTest);
            Check("all of these windows were seen", windows == 6);
        }
    }
}
