using KeePassLib;
using KeePassLib.Keys;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using static SaveTests.Databases;
using static SaveTests.KeePassage;
using static SaveTests.Results;

namespace SaveTests
{
    /// <summary>File > Export, whose copy keeps the database's master key.</summary>
    static class ExportingTests
    {
        public static Action[] All => new Action[] { AfterImporting, OthersAfterImporting };

        /// <summary>Imports with KeePass's own trigger action, which updates its window as the menu does.</summary>
        static void ImportAnother(PwDatabase database, string name)
        {
            AgeKey key = new AgeKey();
            string path = Write(name + "-imported", key, 9);
            KeyFile(name + "-imported", key.MasterKey);
            uint entries = database.RootGroup.GetEntriesCount(true);

            Assembly keePass = typeof(KeePass.Program).Assembly;
            Type actionType = keePass.GetType("KeePass.Ecas.EcasAction");
            object action = Activator.CreateInstance(actionType, true);
            actionType.GetProperty("Parameters").SetValue(action, new List<string>
            {
                path, Format, ((uint)PwMergeMethod.CreateNewUuids).ToString(), string.Empty,
                Path.ChangeExtension(path, ".key"), string.Empty,
            });
            keePass.GetType("KeePass.Ecas.EcasDefaultActionProvider").GetMethod("ImportIntoCurrentDatabase", AnyMember)
                .Invoke(null, new[] { action, null });

            if (database.RootGroup.GetEntriesCount(true) <= entries)
            {
                throw new InvalidOperationException("Nothing was imported, so this tests nothing.");
            }
        }

        static void AfterImporting()
        {
            AgeKey key = new AgeKey();
            string path = Write("age", key);
            byte[] before = File.ReadAllBytes(path);
            PwDatabase database = Open(path, key.CompositeKey);
            Check("export: the copy opens with age", key.Opens(Export(database, "age-copy1")));
            ImportAnother(database, "age1");
            Check("  and after an import that isn't saved", key.Opens(Export(database, "age-copy2")));
            ImportAnother(database, "age2");
            Check("  and after another", key.Opens(Export(database, "age-copy3")));
            Check("  the database's own file is untouched, and it still has unsaved changes",
                database.Modified && File.ReadAllBytes(path).SequenceEqual(before));
            Check("  and saving it then works", Save(database) && key.Opens(path) && key.IsIn(path));
        }

        static void OthersAfterImporting()
        {
            PwDatabase database = Open(Write("password", Password()), Password());
            ImportAnother(database, "password");
            Check("password database, import, export: the copy has no key.age",
                OpensWithoutAge(Export(database, "password-copy"), Password()));

            AgeKey key = new AgeKey();
            database = Open(Write("decrypted", key), KeyFile("decrypted", key.MasterKey));
            ImportAnother(database, "decrypted");
            Check("opened with the decrypted key.age as a key file, import, export: the copy opens with age",
                key.Opens(Export(database, "decrypted-copy")));
        }
    }
}
