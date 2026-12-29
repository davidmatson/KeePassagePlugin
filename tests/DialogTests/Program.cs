using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace DialogTests
{
    /// <summary>
    /// Drives the plugin's real dialogs, answering the prompts and message boxes that come up:
    /// DialogTests GROUP FOLDER runs a group of tests in an empty folder, and writes the results to results.log there.
    /// DialogTests list lists the groups. They don't share anything, so they can run at the same time.
    /// </summary>
    static class Program
    {
        static readonly Dictionary<string, Action> groups = new Dictionary<string, Action>
        {
            ["open-ssh"] = OpeningTests.SshKeys,
            ["open-files"] = OpeningTests.IdentityFiles,
            ["open-plugins"] = OpeningTests.Plugins,
            ["open-retry"] = OpeningTests.TryingAgain,
            ["open-plugin-once"] = OpeningTests.PluginRunsOnce,
            ["open-waiting"] = OpeningTests.Waiting,
            ["open-busy"] = OpeningTests.BusyDialog,
            ["open-message"] = OpeningTests.PluginMessage,
            ["cancel-open"] = CancellingTests.Opening,
            ["cancel-again"] = CancellingTests.OpeningAgain,
            ["cancel-unread"] = CancellingTests.PluginThatDoesNotRead,
            ["cancel-keys"] = CancellingTests.Keyboard,
            ["cancel-create"] = CancellingTests.Creating,
            ["cancel-pin"] = CancellingTests.AfterPin,
            ["create"] = CreatingTests.Recipients,
            ["create-plugin-file"] = CreatingTests.PluginFiles,
            ["create-check"] = CreatingTests.CheckingRecipients,
            ["create-lockout"] = CreatingTests.Lockout,
            ["create-plugin"] = CreatingTests.Plugins,
            ["passphrase"] = PassphraseTests.Creating,
            ["passphrase-refused"] = PassphraseTests.Refused,
            ["title"] = PassphraseTests.Title,
            ["no-age-key"] = PassphraseTests.NoAgeKey,
            ["store"] = StoredIdentityTests.Storing,
            ["store-choice"] = StoredIdentityTests.Choosing,
            ["store-refused"] = StoredIdentityTests.Refusing,
            ["store-yubikey"] = StoredIdentityTests.YubiKey,
            ["store-order"] = StoredIdentityTests.Order,
            ["store-tampered"] = StoredIdentityTests.Tampered,
            ["store-remove"] = StoredIdentityTests.Removing,
            ["button-sizes"] = ButtonSizeTests.Fit,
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
                    TestFiles.Folder = folder;
                    Environment.SetEnvironmentVariable("KPTEST_LOG", TestFiles.PluginLogPath);
                    KeePass.Program.Config.Security.MasterPassword.MinimumLength = 0;
                    Native.SetProcessDPIAware();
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
