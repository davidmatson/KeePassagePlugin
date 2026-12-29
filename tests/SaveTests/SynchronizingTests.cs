using KeePassLib;
using System;
using System.IO;
using System.Linq;
using static SaveTests.Databases;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>Synchronizing with another file, which writes both.</summary>
    static class SynchronizingTests
    {
        public static Action[] All => new Action[]
        {
            OtherHasOldAgeKey, OtherHasOldPassword, OtherHasNewKey, SameKey, FileChangedOnDisk,
        };

        static string Describe(int settingsAge)
        {
            return settingsAge > 0 ? "newer settings" : "older settings";
        }

        static void OtherHasOldAgeKey()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("old-age", oldKey);
            string otherPath = PathOf("old-age-other");
            File.Copy(path, otherPath);
            byte[] before = File.ReadAllBytes(path);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            Check("new key not saved yet, the other file has the old age key: KeePass refuses, and says so",
                Synchronize(database, otherPath) == false && MessageBoxes.Seen.Count > 0);
            Check("  neither file is written, and both open with the old key",
                File.ReadAllBytes(path).SequenceEqual(before) && File.ReadAllBytes(otherPath).SequenceEqual(before) &&
                oldKey.Opens(path) && oldKey.Opens(otherPath));
            Check("  and saving then still writes the new key.age", database.Modified && Save(database) &&
                newKey.Opens(path) && oldKey.Opens(otherPath));
        }

        static void OtherHasOldPassword()
        {
            string path = Write("old-password", Password());
            string otherPath = PathOf("old-password-other");
            File.Copy(path, otherPath);
            byte[] before = File.ReadAllBytes(path);
            PwDatabase database = Open(path, Password());
            AgeKey newKey = ChangeToNewAgeKey(database);
            Check("password to age not saved yet, the other file has the password: refused, neither is written",
                Synchronize(database, otherPath) == false && File.ReadAllBytes(path).SequenceEqual(before) &&
                File.ReadAllBytes(otherPath).SequenceEqual(before));
            Check("  and saving then still writes key.age", Save(database) && newKey.Opens(path));
        }

        static void OtherHasNewKey()
        {
            foreach (int settingsAge in new[] { -1, 1 })
            {
                foreach (bool hasOldKeyDotAge in new[] { false, true })
                {
                    string name = "new" + settingsAge + hasOldKeyDotAge;
                    AgeKey oldKey = new AgeKey();
                    string path = Write(name, oldKey);
                    PwDatabase database = Open(path, oldKey.CompositeKey);
                    AgeKey newKey = ChangeToNewAgeKey(database);
                    string otherPath = Write(name + "-other", newKey.CompositeKey, hasOldKeyDotAge ? oldKey : newKey,
                        settingsAge);
                    Check("new key not saved yet, the other file has it" +
                        (hasOldKeyDotAge ? " but the old key.age, and " : " and ") + Describe(settingsAge) +
                        ": both get the new key.age", Synchronize(database, otherPath) == true &&
                        newKey.Opens(path) && newKey.Opens(otherPath) && KeePassage.PendingKeys.Count == 0);
                    CloseAll();
                }
            }
        }

        static void SameKey()
        {
            foreach (int settingsAge in new[] { -1, 1 })
            {
                AgeKey key = new AgeKey();
                string path = Write("same" + settingsAge, key);
                string otherPath = Write("same-other" + settingsAge, key, settingsAge);
                Check("both files have the same age key, the other " + Describe(settingsAge) + ": both open with it",
                    Synchronize(Open(path, key.CompositeKey), otherPath) == true && key.Opens(path) &&
                    key.Opens(otherPath));
                CloseAll();
            }
        }

        static void FileChangedOnDisk()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("changed", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            ChangeToNewAgeKey(database);
            File.Copy(Write("changed-elsewhere", oldKey, 1), path, overwrite: true);
            KeePass.Program.Config.Application.SaveForceSync = true;
            Check("new key, but another program changed the file: saving synchronizes, which is refused, and the old " +
                "key still opens it", !Save(database) && oldKey.Opens(path));
        }
    }
}
