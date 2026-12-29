using KeePassLib;
using System;
using static SaveTests.Databases;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>Changing the master key, and saving.</summary>
    static class SavingTests
    {
        public static Action[] All => new Action[] { SameKey, AgeToAge, AnotherDatabaseFirst };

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
    }
}
