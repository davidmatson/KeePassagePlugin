using KeePass.Forms;
using KeePass.Plugins;
using KeePassLib;
using KeePassLib.Keys;
using System;
using System.Runtime.CompilerServices;

namespace KeePassagePlugin
{
    /// <summary>
    /// Knows which key.age is each open database's own, and puts that, and the identities stored with it, back after
    /// another database's have replaced them.
    /// </summary>
    sealed class KeyTracker
    {
        // The key.age of each open database's master key, and the identities stored with it. PublicCustomData alone
        // doesn't say which master key its key.age is for: after the master key is changed it holds the old one until
        // the database is saved, and importing can replace it with another database's.
        readonly ConditionalWeakTable<PwDatabase, KnownKey> knownKeys =
            new ConditionalWeakTable<PwDatabase, KnownKey>();

        readonly IPluginHost host;
        readonly string providerName;
        Guid copyEventGuid;

        public KeyTracker(IPluginHost host, string providerName)
        {
            this.host = host;
            this.providerName = providerName;
            host.MainWindow.FileOpened += MainWindow_FileOpened;
            host.MainWindow.FileSaving += MainWindow_FileSaving;
            host.MainWindow.FileSaved += MainWindow_FileSaved;
            host.MainWindow.MasterKeyChanged += MainWindow_MasterKeyChanged;
            host.MainWindow.UIStateUpdated += MainWindow_UIStateUpdated;
        }

        public void Detach()
        {
            host.MainWindow.FileOpened -= MainWindow_FileOpened;
            host.MainWindow.FileSaving -= MainWindow_FileSaving;
            host.MainWindow.FileSaved -= MainWindow_FileSaved;
            host.MainWindow.MasterKeyChanged -= MainWindow_MasterKeyChanged;
            host.MainWindow.UIStateUpdated -= MainWindow_UIStateUpdated;
        }

        void MainWindow_FileOpened(object sender, FileOpenedEventArgs e)
        {
            // KeePass can have the master key changed while it opens a database, before this event. What is known
            // since then is right, and key.age may still be the old master key's.
            if (e.Database?.MasterKey != null && GetKnownKey(e.Database) == null)
            {
                SetKnownKey(e.Database, HeaderFields.Read(e.Database), isInFile: true);
            }
        }

        void MainWindow_MasterKeyChanged(object sender, MasterKeyChangedEventArgs e)
        {
            // Its key.age, if it has one, is attached when the database is saved.
            SetKnownKey(e.Database, new HeaderFields(null, null), isInFile: false);
        }

        void MainWindow_UIStateUpdated(object sender, EventArgs e)
        {
            // KeePass raises no event for importing or exporting, but it always updates its window after importing
            // into the active database. Without this, File > Export would write the imported database's key.age until
            // the database is saved. It does so after exporting too, which may have attached the exported copy's.
            PwDatabase database = host.MainWindow.ActiveDatabase;

            if (database != null && database.IsOpen)
            {
                RestoreKey(database);
            }
        }

        void MainWindow_FileSaving(object sender, FileSavingEventArgs e)
        {
            if (e.Copy)
            {
                copyEventGuid = e.EventGuid;
            }
        }

        void MainWindow_FileSaved(object sender, FileSavedEventArgs e)
        {
            // Saving a copy leaves the database's own file as it was.
            if (e.Success && e.EventGuid != copyEventGuid)
            {
                SetKnownKey(e.Database, HeaderFields.Read(e.Database), isInFile: true);
            }
        }

        /// <summary>
        /// Puts a database's own key.age back if importing has replaced it with another database's, or exporting with
        /// a copy's, with which this one couldn't be opened, and likewise the identities stored in the database. Call
        /// this before a new master key's key.age is attached.
        /// </summary>
        public void RestoreKey(PwDatabase database)
        {
            KnownKey known = GetKnownKey(database);

            if (known == null)
            {
                return;
            }

            if (known.Fields.KeyDotAge == null)
            {
                // With an age key, it only isn't known yet.
                if (!HasAgeKey(database))
                {
                    HeaderFields.Remove(database);
                }
            }
            else
            {
                known.Fields.Write(database);
            }
        }

        /// <summary>Returns whether a database's master key is from this plugin.</summary>
        public bool HasAgeKey(PwDatabase database)
        {
            return database.MasterKey.GetUserKey(typeof(KcpCustomKey)) is KcpCustomKey key && key.Name == providerName;
        }

        /// <summary>
        /// Remembers the key.age that a database is about to be saved with. It isn't enough to do so once it is
        /// saved: that can fail or be cancelled, or only save a copy, and importing can then replace it.
        /// </summary>
        public void RememberKey(PwDatabase database)
        {
            SetKnownKey(database, HeaderFields.Read(database), GetKnownKey(database)?.IsInFile ?? false);
        }

        /// <summary>Returns what is known of a database's current master key, or null.</summary>
        public KnownKey GetKnownKey(PwDatabase database)
        {
            return knownKeys.TryGetValue(database, out KnownKey known) && known.MasterKey == database.MasterKey
                ? known
                : null;
        }

        void SetKnownKey(PwDatabase database, HeaderFields fields, bool isInFile)
        {
            knownKeys.Remove(database);
            knownKeys.Add(database, new KnownKey(database.MasterKey, fields, isInFile));
        }

        public sealed class KnownKey
        {
            public KnownKey(CompositeKey masterKey, HeaderFields fields, bool isInFile)
            {
                MasterKey = masterKey;
                Fields = fields;
                IsInFile = isInFile;
            }

            /// <summary>Compared by reference: KeePass makes a new one whenever the master key is changed.</summary>
            public CompositeKey MasterKey { get; }

            /// <summary>Without a key.age if that isn't known yet, or the master key isn't an age key.</summary>
            public HeaderFields Fields { get; }

            /// <summary>Whether the database's own file has been saved with this master key.</summary>
            public bool IsInFile { get; }
        }
    }
}
