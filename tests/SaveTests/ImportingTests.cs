using KeePass.DataExchange;
using KeePass.Forms;
using KeePassLib;
using KeePassLib.Serialization;
using System;
using System.IO;
using System.Linq;
using static SaveTests.Databases;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>
    /// Importing another age database, which can replace the open one's key.age with its own. If that were saved, the
    /// database could no longer be opened.
    /// </summary>
    static class ImportingTests
    {
        public static Action[] All => new Action[]
        {
            EveryWay, Twice, AfterChangingKey, AfterSavingCopy, AfterFailedSave, KeyChangedWhileOpening, NewDatabase,
            IntoPassword, OpenedWithDecryptedKey, WindowUpdatedBefore,
        };

        static void Import(PwDatabase database, string path, PwMergeMethod method, AgeKey key)
        {
            ImportUtil.Import(database, KeePass.Program.FileFormatPool.Find(Format), IOConnectionInfo.FromPath(path),
                method, key.CompositeKey);
        }

        /// <summary>Imports an age database with newer settings, so that key.age is replaced.</summary>
        static void ImportAnother(PwDatabase database, string name)
        {
            AgeKey key = new AgeKey();
            Import(database, Write(name + "-imported", key, 9), PwMergeMethod.OverwriteExisting, key);

            if (!database.PublicCustomData.GetByteArray("key.age").SequenceEqual(key.KeyDotAge))
            {
                throw new InvalidOperationException("Importing didn't replace key.age, so this tests nothing.");
            }
        }

        static void EveryWay()
        {
            foreach (PwMergeMethod method in new[] { PwMergeMethod.CreateNewUuids, PwMergeMethod.KeepExisting,
                PwMergeMethod.OverwriteExisting, PwMergeMethod.OverwriteIfNewer, PwMergeMethod.Synchronize })
            {
                foreach (int settingsAge in new[] { -1, 1 })
                {
                    string name = method + settingsAge.ToString();
                    AgeKey key = new AgeKey();
                    AgeKey importedKey = new AgeKey();
                    string path = Write(name, key);
                    PwDatabase database = Open(path, key.CompositeKey);
                    Import(database, Write(name + "-imported", importedKey, settingsAge), method, importedKey);
                    Check($"import ({method}) with {(settingsAge > 0 ? "newer" : "older")} settings: still opens",
                        Save(database) && key.Opens(path));
                    CloseAll();
                }
            }
        }

        static void Twice()
        {
            AgeKey key = new AgeKey();
            string path = Write("twice", key);
            PwDatabase database = Open(path, key.CompositeKey);
            ImportAnother(database, "twice1");
            bool isExported = key.IsExportedFor(database);
            bool opensFirst = Save(database) && key.Opens(path);
            ImportAnother(database, "twice2");
            Check("import, save, import, save: still opens, and the Tools menu exports the right key.age", isExported &&
                opensFirst && Save(database) && key.Opens(path) && key.IsExportedFor(database));
        }

        static void AfterChangingKey()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("changed", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            Check("change to another age key: the Tools menu exports nothing until it is saved",
                KeePassage.GetKeyToExport(database) == null);
            ImportAnother(database, "changed");
            Check("  import, save: opens with the new one", Save(database) && newKey.Opens(path) &&
                newKey.IsExportedFor(database));
        }

        static void AfterSavingCopy()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("copied", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            string copy = SaveCopy(database, "copied-copy");
            Check("change to another age key, save a copy: only the copy has the new one", newKey.Opens(copy) &&
                oldKey.Opens(path) && KeePassage.GetKeyToExport(database) == null);
            ImportAnother(database, "copied");
            Check("  import, save: opens with the new one", Save(database) && newKey.Opens(path) &&
                newKey.IsExportedFor(database));
        }

        static void AfterFailedSave()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("failed", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);

            using (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Check("change to another age key, saving fails: the Tools menu still exports nothing",
                    !Save(database) && KeePassage.GetKeyToExport(database) == null);
            }

            ImportAnother(database, "failed");
            Check("  import, save: opens with the new one", Save(database) && newKey.Opens(path));
        }

        static void KeyChangedWhileOpening()
        {
            // KeePass can have the user change the master key before it raises FileOpened.
            AgeKey oldKey = new AgeKey();
            string path = Write("forced", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            KeePassage.Forget(database);
            AgeKey newKey = ChangeToNewAgeKey(database);
            KeePassage.Raise("FileOpened", new FileOpenedEventArgs(database));
            bool isRefused = KeePassage.GetKeyToExport(database) == null;
            ImportAnother(database, "forced");
            Check("master key changed while opening, import, save: opens with the new one", isRefused &&
                Save(database) && newKey.Opens(path) && newKey.IsExportedFor(database));
            Check("  and after saving again", Save(database) && newKey.Opens(path));
        }

        static void NewDatabase()
        {
            AgeKey key = AgeKey.CreatePending();
            string path = PathOf("new");
            MainWindow.DocumentManager.CreateNewDocument(true);
            PwDatabase database = MainWindow.ActiveDatabase;
            database.New(IOConnectionInfo.FromPath(path), key.CompositeKey);
            database.Modified = true;
            KeePassage.Raise("FileCreated", new FileCreatedEventArgs(database));
            ImportAnother(database, "new");
            Check("new database, import before it is first saved: opens", Save(database) && key.Opens(path) &&
                key.IsExportedFor(database));
        }

        static void IntoPassword()
        {
            string path = Write("password", Password());
            PwDatabase database = Open(path, Password());
            ImportAnother(database, "password");
            Check("import into a password database: no key.age", Save(database) && OpensWithoutAge(path, Password()));

            AgeKey key = new AgeKey();
            path = Write("to-password", key);
            database = Open(path, key.CompositeKey);
            ChangeKey(database, Password());
            ImportAnother(database, "to-password");
            Check("age to password, import, save: no key.age", Save(database) && OpensWithoutAge(path, Password()));
        }

        static void OpenedWithDecryptedKey()
        {
            AgeKey key = new AgeKey();
            string path = Write("decrypted", key);
            PwDatabase database = Open(path, KeyFile("decrypted", key.MasterKey));
            ImportAnother(database, "decrypted");
            Check("opened with the decrypted key.age as a key file, import, save: age still opens it",
                Save(database) && key.Opens(path));
        }

        static void WindowUpdatedBefore()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("updated", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            UpdateWindow(isModified: true);
            ImportAnother(database, "updated");
            UpdateWindow(isModified: true);
            Check("change to another age key, import, with KeePass's window updated after each, save: opens with it",
                Save(database) && newKey.Opens(path) && newKey.IsExportedFor(database));
        }
    }
}
