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
    /// what the test asked for: it answers message boxes, and clicks OK or Cancel.
    /// </summary>
    static class Driver
    {
        static readonly List<string> seen = new List<string>();
        static readonly HashSet<object> handled = new HashSet<object>();
        static int remainingOkClicks;
        static bool isBusy;

        /// <summary>The message boxes that the user saw since <see cref="Expect"/>, in order: "BOX ...".</summary>
        public static IReadOnlyList<string> Seen => seen;

        /// <summary>Called once the plugin's dialog is shown.</summary>
        public static Action<Form> Shown { get; set; }

        /// <summary>Called each time before OK is clicked in the plugin's dialog.</summary>
        public static Action<Form> BeforeOk { get; set; }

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
        public static void Expect(int okClicks)
        {
            seen.Clear();
            handled.Clear();
            remainingOkClicks = okClicks;
            Shown = null;
            BeforeOk = null;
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
            if (Native.FindMessageBoxes().Any(HandleMessageBox))
            {
                return;
            }

            Form form = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Visible);

            if (form != null && !isBusy && !Native.FindMessageBoxes().Any())
            {
                UsePluginDialog(form);
            }
        }

        /// <summary>Answers a message box. Returns whether there was something to do.</summary>
        static bool HandleMessageBox(IntPtr box)
        {
            if (!handled.Add(box))
            {
                return false;
            }

            string text = string.Join(" ", Native.FindChildren(box, "Static").Select(Native.GetText)).Trim();
            seen.Add("BOX " + text.Replace("\r", string.Empty).Replace("\n", " ").Replace("  ", " "));
            Native.Click(box, DialogResult.Yes, DialogResult.OK);
            return true;
        }

        static void UsePluginDialog(Form form)
        {
            // Clicking OK only returns once message boxes are closed, and this is called again meanwhile.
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
        const int command = 0x0111;

        delegate bool WindowCallback(IntPtr window, IntPtr parameter);

        /// <summary>Returns the visible message boxes of this thread.</summary>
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

        /// <summary>Clicks the first of these buttons that a dialog has, or else Cancel.</summary>
        public static void Click(IntPtr dialog, params DialogResult[] buttons)
        {
            DialogResult button = buttons.FirstOrDefault(b => GetDlgItem(dialog, (int)b) != IntPtr.Zero);
            PostMessage(dialog, command, (IntPtr)(int)(button == DialogResult.None ? DialogResult.Cancel : button),
                IntPtr.Zero);
        }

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

        [DllImport("user32")]
        static extern bool PostMessage(IntPtr window, int message, IntPtr parameter1, IntPtr parameter2);
    }
}
