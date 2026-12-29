using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace SaveTests
{
    /// <summary>Closes the message boxes that KeePass shows, and notes what they said.</summary>
    static class MessageBoxes
    {
        const int command = 0x0111;

        static readonly HashSet<IntPtr> closed = new HashSet<IntPtr>();

        delegate bool WindowCallback(IntPtr window, IntPtr parameter);

        public static List<string> Seen { get; } = new List<string>();

        public static void StartClosing()
        {
            Timer timer = new Timer { Interval = 50 };
            timer.Tick += (s, e) => EnumThreadWindows(GetCurrentThreadId(), (window, _) =>
            {
                StringBuilder name = new StringBuilder(64);
                GetClassName(window, name, name.Capacity);

                if (IsWindowVisible(window) && name.ToString() == "#32770")
                {
                    Close(window);
                }

                return true;
            }, IntPtr.Zero);
            timer.Start();
        }

        static void Close(IntPtr box)
        {
            if (closed.Add(box))
            {
                StringBuilder all = new StringBuilder();
                EnumChildWindows(box, (child, _) =>
                {
                    StringBuilder text = new StringBuilder(2000);
                    GetWindowText(child, text, text.Capacity);
                    all.Append(text.Replace("\r", string.Empty).Replace('\n', ' ')).Append(' ');
                    return true;
                }, IntPtr.Zero);
                Seen.Add(all.ToString().Trim());
            }

            PostMessage(box, command, (IntPtr)(int)DialogResult.Cancel, IntPtr.Zero);
            PostMessage(box, command, (IntPtr)(int)DialogResult.OK, IntPtr.Zero);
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
        static extern bool PostMessage(IntPtr window, int message, IntPtr parameter1, IntPtr parameter2);
    }
}
