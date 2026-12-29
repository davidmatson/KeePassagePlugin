using KeePass.Plugins;
using KeePass.UI;
using KeePassLib;
using KeePassLib.Utility;
using System;
using System.IO;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    /// <summary>
    /// The Tools menu command that saves the active database's key.age to a file. With that file, "age -d" can make
    /// a key file that opens the database without the plugin.
    /// </summary>
    sealed class KeyExporter
    {
        readonly IPluginHost host;
        readonly KeyTracker keyTracker;
        readonly string providerName;

        public KeyExporter(IPluginHost host, KeyTracker keyTracker, string providerName)
        {
            this.host = host;
            this.keyTracker = keyTracker;
            this.providerName = providerName;
        }

        public ToolStripMenuItem CreateMenuItem()
        {
            return new ToolStripMenuItem("Export age-Encrypted Key (key.age)...", null, (s, e) => Export());
        }

        /// <summary>
        /// Returns the key.age that a database's file was encrypted with, or null and why it can't be exported.
        /// </summary>
        byte[] GetKeyToExport(PwDatabase database, out string problem)
        {
            problem = null;

            if (database == null || !database.IsOpen)
            {
                problem = "Open a database first.";
                return null;
            }

            if (!keyTracker.HasAgeKey(database))
            {
                problem = "This database's master key isn't from the \"" + providerName + "\" key provider, so " +
                    "there is no age-encrypted key to export.";
                return null;
            }

            KeyTracker.KnownKey known = keyTracker.GetKnownKey(database);

            if (known == null || !known.IsInFile)
            {
                problem = "This database hasn't been saved since its master key was created or changed. " +
                    "Save it first, and then export the key.";
                return null;
            }

            if (known.Fields.KeyDotAge == null)
            {
                problem = "This database does not contain an age-encrypted key.";
            }

            return known.Fields.KeyDotAge;
        }

        void Export()
        {
            PwDatabase database = host.MainWindow.ActiveDatabase;
            byte[] keyDotAge = GetKeyToExport(database, out string problem);

            if (keyDotAge == null)
            {
                MessageService.ShowWarning(problem);
                return;
            }

            string suggestedName = UrlUtil.StripExtension(UrlUtil.GetFileName(database.IOConnectionInfo.Path)) +
                ".key.age";
            SaveFileDialogEx dialog = UIUtil.CreateSaveFileDialog("Export age-Encrypted Key", suggestedName,
                "age Files (*.age)|*.age|All Files (*.*)|*.*", 1, "age", "KeePassageExportedKey");

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                File.WriteAllBytes(dialog.FileName, keyDotAge);
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(dialog.FileName, exception.Message);
                return;
            }

            MessageService.ShowInfo(dialog.FileName, "The exported file is this database's master key, encrypted the " +
                "same way as in the database.", "If you change the master key later, this file will no longer work " +
                "for the database. Export it again then.");
        }
    }
}
