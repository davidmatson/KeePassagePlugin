using KeePass.DataExchange;
using KeePass.Forms;
using KeePassLib;
using KeePassLib.Collections;
using KeePassLib.Interfaces;
using KeePassLib.Keys;
using KeePassLib.Serialization;
using System;
using System.IO;
using System.Linq;
using System.Text;

namespace SaveTests
{
    /// <summary>Database files, and what the user does with them in KeePass.</summary>
    static class Databases
    {
        public const string Format = "KeePass KDBX (2.x)";
        const string keyDotAgeField = "key.age";
        const string identitiesField = "age.identities";

        static string folder;

        public static MainForm MainWindow { get; private set; }

        public static void Initialize(MainForm mainForm, string testFolder)
        {
            MainWindow = mainForm;
            folder = testFolder;
        }

        // ---- Keys ----

        public static CompositeKey Key(params IUserKey[] userKeys)
        {
            CompositeKey key = new CompositeKey();

            foreach (IUserKey userKey in userKeys)
            {
                key.AddUserKey(userKey);
            }

            return key;
        }

        public static CompositeKey Password()
        {
            return Key(new KcpPassword("p"));
        }

        /// <summary>Writes a key file. Returns the key that it gives.</summary>
        public static CompositeKey KeyFile(string name, byte[] content = null)
        {
            string path = Path.Combine(folder, name + ".key");
            File.WriteAllBytes(path, content ?? Encoding.UTF8.GetBytes("some key file"));
            return Key(new KcpKeyFile(path));
        }

        // ---- Files, without KeePass's window or the plugin ----

        public static string PathOf(string name)
        {
            return Path.Combine(folder, name + ".kdbx");
        }

        /// <summary>Writes a database file.</summary>
        /// <param name="name">Its name, without an extension.</param>
        /// <param name="key">Its master key.</param>
        /// <param name="ageKey">The key whose key.age to put in it, with the identities stored beside that, or null.
        /// </param>
        /// <param name="settingsAge">When its settings were last changed, in days. When databases are synchronized, or
        /// imported in some ways, the newer settings win, and what plugins store is among them.</param>
        public static string Write(string name, CompositeKey key, AgeKey ageKey = null, int settingsAge = 0)
        {
            PwDatabase database = new PwDatabase();
            database.New(IOConnectionInfo.FromPath(PathOf(name)), key);
            database.RootGroup.AddEntry(new PwEntry(true, true), true);

            if (ageKey != null)
            {
                database.PublicCustomData.SetByteArray(keyDotAgeField, ageKey.KeyDotAge);

                if (ageKey.Identities != null)
                {
                    database.PublicCustomData.SetByteArray(identitiesField, ageKey.Identities);
                }
            }

            database.SettingsChanged = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddDays(settingsAge);
            database.Save(null);
            database.Close();
            return PathOf(name);
        }

        /// <summary>Writes a database file whose master key is an age key.</summary>
        public static string Write(string name, AgeKey key, int settingsAge = 0)
        {
            return Write(name, key.CompositeKey, key, settingsAge);
        }

        /// <summary>
        /// Returns the key.age in a database file, or null, having made sure that the identities stored in the file are
        /// the ones that belong to it.
        /// </summary>
        public static byte[] ReadKeyDotAge(string path)
        {
            VariantDictionary data = PwDatabase.LoadHeader(IOConnectionInfo.FromPath(path)).PublicCustomData;
            byte[] keyDotAge = data.GetByteArray(keyDotAgeField);
            byte[] identities = data.GetByteArray(identitiesField);
            byte[] expected = AgeKey.FindIdentities(keyDotAge);

            if (!(identities ?? new byte[0]).SequenceEqual(expected ?? new byte[0]))
            {
                throw new InvalidDataException(path + " has the wrong stored identities.");
            }

            return keyDotAge;
        }

        public static bool Opens(string path, CompositeKey key)
        {
            PwDatabase database = new PwDatabase();

            try
            {
                database.Open(IOConnectionInfo.FromPath(path), key, null);
                return true;
            }
            catch (InvalidCompositeKeyException)
            {
                return false;
            }
            finally
            {
                database.Close();
            }
        }

        /// <summary>Returns whether a file opens with a key that isn't age's, and has no key.age.</summary>
        public static bool OpensWithoutAge(string path, CompositeKey key)
        {
            return ReadKeyDotAge(path) == null && Opens(path, key);
        }

        // ---- What the user does in KeePass ----

        public static PwDatabase Open(string path, CompositeKey key)
        {
            MainWindow.OpenDatabase(IOConnectionInfo.FromPath(path), key, true);
            PwDatabase database = MainWindow.ActiveDatabase;

            if (!database.IsOpen || database.IOConnectionInfo.Path != path)
            {
                throw new InvalidOperationException(path + " wasn't opened.");
            }

            return database;
        }

        public static void CloseAll()
        {
            foreach (PwDatabase database in MainWindow.DocumentManager.GetOpenDatabases())
            {
                database.Modified = false;
                MainWindow.DocumentManager.ActiveDatabase = database;
                typeof(MainForm).GetMethod("CloseDocument", KeePassage.AnyMember)
                    .Invoke(MainWindow, new object[] { null, false, false, false, true });
            }

            KeePassage.PendingKeys.Clear();
        }

        /// <summary>Does what File > Change Master Key does once its dialog is closed with OK.</summary>
        public static void ChangeKey(PwDatabase database, CompositeKey key)
        {
            database.MasterKey = key;
            database.MasterKeyChanged = DateTime.UtcNow;
            database.Modified = true;
            KeePassage.Raise("MasterKeyChanged", new MasterKeyChangedEventArgs(database));
        }

        /// <summary>Changes the master key to a new age key, which isn't in the file until the database is saved.
        /// </summary>
        public static AgeKey ChangeToNewAgeKey(PwDatabase database, string path = null)
        {
            AgeKey key = AgeKey.CreatePending(path);
            ChangeKey(database, key.CompositeKey);
            return key;
        }

        /// <summary>Returns whether the database was saved.</summary>
        public static bool Save(PwDatabase database)
        {
            MainWindow.SaveDatabase(database, null);
            return !database.Modified;
        }

        /// <summary>Does what File > Save As > Save Copy to File does.</summary>
        public static string SaveCopy(PwDatabase database, string name)
        {
            MainWindow.SaveDatabaseAs(database, IOConnectionInfo.FromPath(PathOf(name)), false, null, true);
            return PathOf(name);
        }

        /// <summary>Returns whether it worked, or null if there was nothing to do.</summary>
        public static bool? Synchronize(PwDatabase database, string path)
        {
            return ImportUtil.Synchronize(database, MainWindow, IOConnectionInfo.FromPath(path), false, MainWindow);
        }

        /// <summary>Does what KeePass does to its window after most things.</summary>
        public static void UpdateWindow(bool isModified)
        {
            MainWindow.UpdateUI(false, null, isModified, null, isModified, null, false);
        }

        /// <summary>Does what File > Export does for a copy that keeps the database's own master key.</summary>
        public static string Export(PwDatabase database, string name)
        {
            // Not through ExportUtil, which first asks for the current master key in a dialog.
            using (Stream stream = File.Create(PathOf(name)))
            {
                Export(database, stream);
            }

            return PathOf(name);
        }

        /// <summary>
        /// Does what File > Export does for a copy with a master key of its own, once the dialogs have given it one.
        /// </summary>
        public static void ExportWithKey(PwDatabase database, AgeKey key, string path)
        {
            CompositeKey ownKey = database.MasterKey;
            database.MasterKey = key.CompositeKey;

            try
            {
                using (Stream stream = IOConnection.OpenWrite(IOConnectionInfo.FromPath(path)))
                {
                    Export(database, stream);
                }
            }
            finally
            {
                database.MasterKey = ownKey;
            }

            UpdateWindow(isModified: false);
        }

        static void Export(PwDatabase database, Stream stream)
        {
            KeePass.Program.FileFormatPool.Find(Format)
                .Export(new PwExportInfo(database.RootGroup, database), stream, new NullStatusLogger());
        }
    }
}
