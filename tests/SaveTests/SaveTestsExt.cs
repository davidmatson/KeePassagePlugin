using KeePass.Plugins;
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SaveTests
{
    /// <summary>
    /// A KeePass plugin that tests KeePassage in the real KeePass: it drives KeePass's own code for opening, saving,
    /// synchronizing, importing and exporting, and then looks at the files. It runs the group of tests that the
    /// environment variable SAVETESTS_GROUP names in the empty folder SAVETESTS_FOLDER, writes the results to
    /// results.log there, and ends KeePass. For SAVETESTS_IDENTITIES, see <see cref="AgeKey"/>.
    /// </summary>
    public sealed class SaveTestsExt : Plugin
    {
        static readonly Dictionary<string, Func<Action[]>> groups = new Dictionary<string, Func<Action[]>>
        {
            ["save"] = () => SavingTests.All,
            ["synchronize"] = () => SynchronizingTests.All,
            ["import"] = () => ImportingTests.All,
            ["export"] = () => ExportingTests.All,
        };

        public override bool Initialize(IPluginHost host)
        {
            // Once KeePass has loaded the other plugins and shown its window.
            Timer timer = new Timer { Interval = 300 };
            timer.Tick += (s, e) =>
            {
                if (host.MainWindow.Visible)
                {
                    timer.Stop();
                    Run(host);
                }
            };
            timer.Start();
            return true;
        }

        static void Run(IPluginHost host)
        {
            string folder = Environment.GetEnvironmentVariable("SAVETESTS_FOLDER");

            using (Results.Open(Path.Combine(folder, "results.log")))
            {
                try
                {
                    MessageBoxes.StartClosing();
                    Databases.Initialize(host.MainWindow, folder);
                    KeePassage.Initialize(host);

                    foreach (Action test in groups[Environment.GetEnvironmentVariable("SAVETESTS_GROUP")]())
                    {
                        Run(test);
                    }
                }
                catch (Exception exception)
                {
                    Results.Check("no exception: " + exception, false);
                }
            }

            // Not Environment.Exit, during which KeePass sometimes crashes, as this is called by its message loop.
            TerminateProcess(GetCurrentProcess(), Results.Failures);
        }

        static void Run(Action test)
        {
            try
            {
                MessageBoxes.Seen.Clear();
                KeePass.Program.Config.Application.SaveForceSync = false;
                test();
            }
            catch (Exception exception)
            {
                Results.Check(test.Method.Name + " has no exception: " + exception, false);
            }

            Databases.CloseAll();
        }

        [DllImport("kernel32")]
        static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32")]
        static extern bool TerminateProcess(IntPtr process, int exitCode);
    }

    static class Results
    {
        static StreamWriter writer;

        public static int Failures { get; private set; }

        public static IDisposable Open(string path)
        {
            writer = new StreamWriter(path) { AutoFlush = true };
            return writer;
        }

        /// <param name="what">What was tested. Starts with spaces if it goes on from the test before.</param>
        /// <param name="passed">Whether it is so.</param>
        public static void Check(string what, bool passed)
        {
            writer.WriteLine((passed ? "ok    " : "FAIL  ") + what);

            if (!passed)
            {
                Failures++;
                writer.WriteLine("      message boxes: " + string.Join(" | ", MessageBoxes.Seen));
            }
        }
    }
}
