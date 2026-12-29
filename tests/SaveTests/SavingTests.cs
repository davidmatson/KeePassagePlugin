using KeePassLib;
using KeePassLib.Keys;
using System;
using System.IO;
using System.Linq;
using static SaveTests.Databases;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>Changing the master key, and saving.</summary>
    static class SavingTests
    {
        public static Action[] All => new Action[]
        {
            AgeToPassword, LeftoverKeyDotAge, AgeToKeyFile, DecryptedKeyAsKeyFile, SameKey, AgeToAge,
            AgeToPasswordToAge, Copy, AnotherDatabaseFirst, UnrelatedFile,
        };

        static void AgeToPassword()
        {
            AgeKey key = new AgeKey();
            string path = Write("to-password", key);
            PwDatabase database = Open(path, key.CompositeKey);
            ChangeKey(database, Password());
            Check("age to password: until it is saved, the file still opens with age", key.Opens(path));
            Check("  and saving removes key.age", Save(database) && OpensWithoutAge(path, Password()));
        }

        static void LeftoverKeyDotAge()
        {
            string path = Write("leftover", Password(), new AgeKey());
            Check("a password database with a leftover key.age: saving removes it",
                Save(Open(path, Password())) && OpensWithoutAge(path, Password()));

            CompositeKey both = Key(new KcpPassword("p"), KeyFile("leftover").UserKeys.Single());
            path = Write("leftover-both", both, new AgeKey());
            Check("  and so with a password and a key file", Save(Open(path, both)) && OpensWithoutAge(path, both));
        }

        static void AgeToKeyFile()
        {
            AgeKey key = new AgeKey();
            string path = Write("to-key-file", key);
            PwDatabase database = Open(path, key.CompositeKey);
            CompositeKey keyFile = KeyFile("to-key-file");
            ChangeKey(database, keyFile);
            Check("age to key file: saving removes key.age", Save(database) && OpensWithoutAge(path, keyFile));
        }

        static void DecryptedKeyAsKeyFile()
        {
            AgeKey key = new AgeKey();
            string path = Write("decrypted", key);
            Check("opened with the decrypted key.age as a key file: saving keeps key.age",
                Save(Open(path, KeyFile("decrypted", key.MasterKey))) && key.Opens(path));
        }

        static void SameKey()
        {
            AgeKey key = new AgeKey();
            string path = Write("same", key);
            PwDatabase database = Open(path, key.CompositeKey);
            Check("saving keeps the key.age in use", Save(database) && Save(database) && key.Opens(path) &&
                key.IsIn(path));
        }

        static void AgeToAge()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("to-age", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            Check("age to another age key: saving writes the new key.age",
                Save(database) && newKey.Opens(path) && !oldKey.Opens(path));
        }

        static void AgeToPasswordToAge()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("to-password-to-age", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            ChangeKey(database, Password());
            AgeKey newKey = ChangeToNewAgeKey(database);
            Check("age to password to age, and only then saved", Save(database) && newKey.Opens(path));
        }

        static void Copy()
        {
            AgeKey key = new AgeKey();
            string path = Write("original", key);
            PwDatabase database = Open(path, key.CompositeKey);
            ChangeKey(database, Password());
            byte[] before = File.ReadAllBytes(path);
            string copy = SaveCopy(database, "copy");
            Check("age to password, then a copy is saved: the copy has no key.age, and the original is untouched",
                OpensWithoutAge(copy, Password()) && File.ReadAllBytes(path).SequenceEqual(before));
        }

        static void AnotherDatabaseFirst()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("one", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey otherKey = new AgeKey();
            string otherPath = Write("another", otherKey);
            PwDatabase other = Open(otherPath, otherKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database);
            other.Modified = true;
            Check("one database's key is changed, and another is saved first: that one keeps its own", Save(other) &&
                otherKey.Opens(otherPath) && oldKey.Opens(path) && KeePassage.PendingKeys.Count == 1);
            Check("  and then the first gets its new one",
                Save(database) && newKey.Opens(path) && otherKey.Opens(otherPath));
        }

        static void UnrelatedFile()
        {
            AgeKey oldKey = new AgeKey();
            string path = Write("changed", oldKey);
            PwDatabase database = Open(path, oldKey.CompositeKey);
            AgeKey newKey = ChangeToNewAgeKey(database, path);

            using (KeePassLib.Serialization.IOConnection.OpenWrite(
                KeePassLib.Serialization.IOConnectionInfo.FromPath(PathOf("unrelated"))))
            {
            }

            Check("writing an unrelated file leaves the new key for the save", KeePassage.PendingKeys.Count == 1 &&
                Save(database) && KeePassage.PendingKeys.Count == 0 && newKey.Opens(path));
        }
    }
}
