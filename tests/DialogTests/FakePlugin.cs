using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace DialogTests
{
    /// <summary>
    /// The age plugin that tests use, in the FakePlugin project. RunTests.ps1 puts it in the PATH as age-plugin-kptest,
    /// and again as age-plugin-yubikey.
    /// </summary>
    static class FakePlugin
    {
        /// <summary>How it behaves: see KPTEST_MODE in the FakePlugin project.</summary>
        public static string Mode
        {
            set => Environment.SetEnvironmentVariable("KPTEST_MODE", value);
        }

        /// <summary>What it did since <see cref="Driver.Expect"/>.</summary>
        public static string[] Log => File.Exists(TestFiles.PluginLogPath)
            ? File.ReadAllLines(TestFiles.PluginLogPath)
            : new string[0];

        /// <summary>How often it was started.</summary>
        public static int Starts => Log.Count(line => line.StartsWith("started "));

        public static void Reset()
        {
            Mode = null;
            File.Delete(TestFiles.PluginLogPath);
        }

        /// <summary>Returns whether it was started, and is no longer running.</summary>
        public static bool HasEnded()
        {
            int[] ids = Log.Where(line => line.StartsWith("started ")).Select(line => int.Parse(line.Split(' ')[1]))
                .ToArray();
            return ids.Length > 0 && ids.All(HasEnded);
        }

        static bool HasEnded(int id)
        {
            try
            {
                using (Process process = Process.GetProcessById(id))
                {
                    return process.WaitForExit(2000);
                }
            }
            catch (ArgumentException)
            {
                return true;
            }
        }
    }
}
