using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace DialogTests
{
    /// <summary>
    /// Drives the plugin's real dialogs, answering the message boxes that come up:
    /// DialogTests GROUP FOLDER runs a group of tests in an empty folder, and writes the results to results.log there.
    /// DialogTests list lists the groups. They don't share anything, so they can run at the same time.
    /// </summary>
    static class Program
    {
        static readonly Dictionary<string, Action> groups = new Dictionary<string, Action>
        {
            ["passphrase"] = PassphraseTests.Creating,
            ["passphrase-refused"] = PassphraseTests.Refused,
            ["title"] = PassphraseTests.Title,
            ["no-age-key"] = PassphraseTests.NoAgeKey,
        };

        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length != 2)
            {
                Console.WriteLine(string.Join(Environment.NewLine, groups.Keys));
                return 0;
            }

            string folder = Path.GetFullPath(args[1]);

            using (Results.Open(Path.Combine(folder, "results.log")))
            {
                try
                {
                    PassphraseTests.Folder = folder;
                    KeePass.Program.Config.Security.MasterPassword.MinimumLength = 0;
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false); // As KeePass does.
                    Driver.Start();
                    groups[args[0]]();
                }
                catch (Exception exception)
                {
                    Results.Check("no exception: " + exception, false);
                }
            }

            return Results.Failures;
        }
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
                writer.WriteLine("      the user saw: " + string.Join(" | ", Driver.Seen));
            }
        }
    }
}
