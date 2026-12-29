using KeePassagePlugin.Forms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DialogTests
{
    /// <summary>
    /// Plays the user. While a dialog of the plugin is open, a timer looks at what is on the screen, notes it, and does
    /// what the test asked for: it answers prompts and message boxes, and clicks OK or Cancel.
    /// </summary>
    static class Driver
    {
        static readonly List<string> seen = new List<string>();
        static readonly Queue<string> answers = new Queue<string>();
        static readonly HashSet<object> handled = new HashSet<object>();
        static readonly HashSet<IntPtr> closing = new HashSet<IntPtr>();
        static int remainingOkClicks;
        static bool isBusy;

        /// <summary>
        /// What the user saw since <see cref="Expect"/>, in order: "PROMPT ...", "BOX ..." for a message box, and
        /// "MESSAGE ..." for the window that shows what a plugin is waiting for.
        /// </summary>
        public static IReadOnlyList<string> Seen => seen;

        /// <summary>Whether to answer questions with No.</summary>
        public static bool AnswersNo { get; set; }

        /// <summary>Whether to answer questions with Cancel, or OK if they don't have it.</summary>
        public static bool CancelsBoxes { get; set; }

        /// <summary>The file to choose in the next file dialog, which is cancelled if this is null.</summary>
        public static string FileToChoose { get; set; }

        /// <summary>Called once the plugin's dialog is shown.</summary>
        public static Action<Form> Shown { get; set; }

        /// <summary>Called each time before OK is clicked in the plugin's dialog.</summary>
        public static Action<Form> BeforeOk { get; set; }

        /// <summary>Called before a prompt is answered.</summary>
        public static Action<Form> BeforeAnswer { get; set; }

        /// <summary>Called with the text of a message box, once it has been answered.</summary>
        public static Action<string> AfterBox { get; set; }

        /// <summary>Called again and again while a plugin's message is shown.</summary>
        public static Action<Form> WhileMessage { get; set; }

        public static void Start()
        {
            Timer timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) =>
            {
                try
                {
                    Step();
                }
                catch (Exception exception)
                {
                    seen.Add("EXCEPTION " + exception);
                }
            };
            timer.Start();
        }

        /// <summary>Prepares for the next dialog.</summary>
        /// <param name="okClicks">How often to click OK in it before cancelling it.</param>
        /// <param name="promptAnswers">What to enter in the prompts that come up. Null, or none left, cancels one.
        /// </param>
        public static void Expect(int okClicks, params string[] promptAnswers)
        {
            seen.Clear();
            answers.Clear();
            handled.Clear();
            closing.Clear();
            remainingOkClicks = okClicks;
            AnswersNo = false;
            CancelsBoxes = false;
            FileToChoose = null;
            Shown = null;
            BeforeOk = null;
            BeforeAnswer = null;
            WhileMessage = null;
            AfterBox = null;

            foreach (string answer in promptAnswers)
            {
                answers.Enqueue(answer);
            }

            FakePlugin.Reset();
        }

        /// <summary>Returns whether the user saw exactly these, given parts of their texts.</summary>
        public static bool Saw(params string[] expected)
        {
            return seen.Count == expected.Length && seen.Zip(expected, (text, part) => text.Contains(part)).All(x => x);
        }

        public static IEnumerable<T> Find<T>(Control parent)
        {
            return parent.Controls.Cast<Control>().SelectMany(child => new[] { child }.Concat(Find<Control>(child)))
                .OfType<T>();
        }

        static void Step()
        {
            if (Native.FindMessageBoxes().Any(HandleSystemDialog))
            {
                return;
            }

            foreach (Form form in Application.OpenForms.Cast<Form>().Where(form => form.Visible).ToArray())
            {
                if (form is TextInputForm)
                {
                    if (handled.Add(form))
                    {
                        AnswerPrompt(form);
                        return;
                    }
                }
                else if (form.Text == "age plugin")
                {
                    NoteMessage(form);
                }
                else if (!isBusy && !Application.OpenForms.OfType<TextInputForm>().Any() &&
                    !Native.FindMessageBoxes().Any())
                {
                    UsePluginDialog(form);
                    return;
                }
            }
        }

        /// <summary>Handles a message box or a file dialog. Returns whether there was something to do.</summary>
        static bool HandleSystemDialog(IntPtr dialog)
        {
            IntPtr fileName = Native.FindChildren(dialog, "Edit").FirstOrDefault();

            if (fileName == IntPtr.Zero)
            {
                if (!handled.Add(dialog))
                {
                    return false;
                }

                string text = string.Join(" ", Native.FindChildren(dialog, "Static").Select(Native.GetText)).Trim();
                seen.Add("BOX " + text.Replace("\r", string.Empty).Replace("\n", " ").Replace("  ", " "));
                DialogResult answer = CancelsBoxes ? DialogResult.Cancel
                    : AnswersNo ? DialogResult.No
                    : DialogResult.Yes;
                Native.Click(dialog, answer, DialogResult.OK);
                AfterBox?.Invoke(text);
                return true;
            }

            // It isn't ready the first time that it is seen.
            if (!handled.Add(dialog) && !closing.Contains(dialog))
            {
                if (FileToChoose != null)
                {
                    Native.SetText(fileName, FileToChoose);
                }

                Native.Click(dialog, FileToChoose != null ? DialogResult.OK : DialogResult.Cancel);
                FileToChoose = null;
                closing.Add(dialog);
            }

            return true;
        }

        static void AnswerPrompt(Form form)
        {
            seen.Add("PROMPT " + Find<Label>(form).First().Text);
            BeforeAnswer?.Invoke(form);
            string answer = answers.Count > 0 ? answers.Dequeue() : null;

            if (answer != null)
            {
                Find<TextBox>(form).First().Text = answer;
            }

            ClickButton(form, answer != null ? DialogResult.OK : DialogResult.Cancel);
        }

        static void NoteMessage(Form form)
        {
            string text = "MESSAGE " + Find<Label>(form).First().Text;

            if (seen.LastOrDefault() != text)
            {
                seen.Add(text);
            }

            WhileMessage?.Invoke(form);
        }

        static void UsePluginDialog(Form form)
        {
            // Clicking OK only returns once the plugin is done, and this is called again meanwhile.
            isBusy = true;

            try
            {
                if (handled.Add(form))
                {
                    Shown?.Invoke(form);
                }

                if (remainingOkClicks > 0)
                {
                    remainingOkClicks--;
                    BeforeOk?.Invoke(form);
                    ClickButton(form, DialogResult.OK);
                }
                else
                {
                    ClickButton(form, DialogResult.Cancel);
                }
            }
            finally
            {
                isBusy = false;
            }
        }

        static void ClickButton(Form form, DialogResult result)
        {
            Find<Button>(form).First(button => button.DialogResult == result).PerformClick();
        }
    }

    static class Native
    {
        const int keyDown = 0x0100;
        const int keyUp = 0x0101;
        const int leftButtonDown = 0x0201;
        const int leftButtonUp = 0x0202;
        const int setText = 0x000C;
        const int command = 0x0111;
        const int systemCommand = 0x0112;
        const int closeCommand = 0xF060;

        delegate bool WindowCallback(IntPtr window, IntPtr parameter);

        /// <summary>Returns the visible message boxes and file dialogs of this thread.</summary>
        public static List<IntPtr> FindMessageBoxes()
        {
            var found = new List<IntPtr>();
            EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
            {
                if (IsWindowVisible(window) && GetClass(window) == "#32770")
                {
                    found.Add(window);
                }

                return true;
            }, IntPtr.Zero);
            return found;
        }

        public static List<IntPtr> FindChildren(IntPtr window, string className)
        {
            var found = new List<IntPtr>();
            EnumChildWindows(window, (child, _) =>
            {
                if (GetClass(child) == className)
                {
                    found.Add(child);
                }

                return true;
            }, IntPtr.Zero);
            return found;
        }

        static string GetClass(IntPtr window)
        {
            StringBuilder name = new StringBuilder(256);
            GetClassName(window, name, name.Capacity);
            return name.ToString();
        }

        public static string GetText(IntPtr window)
        {
            StringBuilder text = new StringBuilder(4096);
            GetWindowText(window, text, text.Capacity);
            return text.ToString();
        }

        public static void SetText(IntPtr window, string text)
        {
            SendMessage(window, setText, IntPtr.Zero, text);
        }

        /// <summary>Clicks the first of these buttons that a dialog has, or else Cancel.</summary>
        public static void Click(IntPtr dialog, params DialogResult[] buttons)
        {
            DialogResult button = buttons.FirstOrDefault(b => GetDlgItem(dialog, (int)b) != IntPtr.Zero);
            PostMessage(dialog, command, (IntPtr)(int)(button == DialogResult.None ? DialogResult.Cancel : button),
                IntPtr.Zero);
        }

        /// <summary>Clicks with the mouse, which unlike PerformClick also moves the focus.</summary>
        public static void Click(Control control)
        {
            IntPtr position = (IntPtr)0x00050005;
            PostMessage(control.Handle, leftButtonDown, (IntPtr)1, position);
            PostMessage(control.Handle, leftButtonUp, IntPtr.Zero, position);
        }

        public static void Press(Form form, Keys key)
        {
            IntPtr window = form.ActiveControl?.Handle ?? form.Handle;
            PostMessage(window, keyDown, (IntPtr)(int)key, IntPtr.Zero);
            PostMessage(window, keyUp, (IntPtr)(int)key, IntPtr.Zero);
        }

        /// <summary>Closes a window as Alt+F4 does.</summary>
        public static void Close(Form form)
        {
            PostMessage(form.Handle, systemCommand, (IntPtr)closeCommand, IntPtr.Zero);
        }

        /// <summary>Has this process's windows scaled by Windows Forms, as KeePass's are, not by Windows.</summary>
        [DllImport("user32")]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32")]
        static extern uint GetCurrentThreadId();

        [DllImport("user32")]
        static extern bool EnumThreadWindows(uint thread, WindowCallback callback, IntPtr parameter);

        [DllImport("user32")]
        static extern bool EnumChildWindows(IntPtr window, WindowCallback callback, IntPtr parameter);

        [DllImport("user32")]
        static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr window, StringBuilder name, int capacity);

        [DllImport("user32", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr window, StringBuilder text, int capacity);

        [DllImport("user32")]
        static extern IntPtr GetDlgItem(IntPtr dialog, int id);

        [DllImport("user32", CharSet = CharSet.Unicode)]
        static extern IntPtr SendMessage(IntPtr window, int message, IntPtr parameter, string text);

        [DllImport("user32")]
        static extern bool PostMessage(IntPtr window, int message, IntPtr parameter1, IntPtr parameter2);
    }
}
