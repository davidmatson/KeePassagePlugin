using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace HiddenRun
{
    /// <summary>
    /// Runs a program on a desktop of its own, where its windows work but aren't seen and can't take the focus, and
    /// waits for it: HiddenRun TIMEOUT-SECONDS PROGRAM [ARGUMENTS]. Returns the program's exit code.
    /// </summary>
    static class Program
    {
        const int timedOut = 99;
        const uint genericAll = 0x10000000;

        static int Main(string[] args)
        {
            string desktop = "HiddenRun" + Process.GetCurrentProcess().Id;

            // It is closed when this process ends.
            if (CreateDesktop(desktop, IntPtr.Zero, IntPtr.Zero, 0, genericAll, IntPtr.Zero) == IntPtr.Zero)
            {
                throw new Win32Exception();
            }

            StartupInfo startupInfo = new StartupInfo { Desktop = desktop };
            startupInfo.Size = Marshal.SizeOf(startupInfo);
            StringBuilder commandLine = new StringBuilder(string.Join(" ", args.Skip(1).Select(a => "\"" + a + "\"")));

            if (!CreateProcess(null, commandLine, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null,
                ref startupInfo, out ProcessInformation information))
            {
                throw new Win32Exception();
            }

            using (Process process = Process.GetProcessById(information.ProcessId))
            {
                if (!process.WaitForExit(int.Parse(args[0]) * 1000))
                {
                    process.Kill();
                    return timedOut;
                }

                GetExitCodeProcess(information.Process, out int exitCode);
                return exitCode;
            }
        }

        [DllImport("user32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern IntPtr CreateDesktop(string name, IntPtr device, IntPtr deviceMode, int flags, uint access,
            IntPtr securityAttributes);

        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        static extern bool CreateProcess(string application, StringBuilder commandLine, IntPtr processAttributes,
            IntPtr threadAttributes, bool inheritHandles, uint flags, IntPtr environment, string directory,
            ref StartupInfo startupInfo, out ProcessInformation information);

        [DllImport("kernel32")]
        static extern bool GetExitCodeProcess(IntPtr process, out int exitCode);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct StartupInfo
        {
            public int Size;
            public string Reserved, Desktop, Title;
            public int X, Y, Width, Height, WidthInCharacters, HeightInCharacters, FillAttribute, Flags;
            public short ShowWindow, Reserved2Size;
            public IntPtr Reserved2, Input, Output, Error;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct ProcessInformation
        {
            public IntPtr Process, Thread;
            public int ProcessId, ThreadId;
        }
    }
}
