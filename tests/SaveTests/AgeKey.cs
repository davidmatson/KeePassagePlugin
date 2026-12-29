using AgeSharp;
using KeePassLib.Keys;
using KeePassLib.Serialization;
using System;
using System.Linq;

namespace SaveTests
{
    /// <summary>A master key that is encrypted with age, to an identity of its own.</summary>
    sealed class AgeKey
    {
        readonly object result;

        public AgeKey()
        {
            Identity = X25519Identity.Generate();
            result = KeePassage.CreateKey(Identity.Recipient);
            MasterKey = (byte[])((byte[])KeePassage.GetField(result, "MasterKey")).Clone();
            KeyDotAge = (byte[])KeePassage.GetField(result, "EncryptedMasterKey");
            CompositeKey = Databases.Key(ToUserKey(MasterKey));
        }

        public X25519Identity Identity { get; }

        public byte[] MasterKey { get; }

        public byte[] KeyDotAge { get; }

        public CompositeKey CompositeKey { get; }

        /// <summary>Makes a key that was just created with the plugin's dialog, and isn't in a file yet.</summary>
        /// <param name="path">The database file that it was created for, or null for one that isn't known.</param>
        public static AgeKey CreatePending(string path = null)
        {
            AgeKey key = new AgeKey();

            if (path != null)
            {
                KeePassage.SetField(key.result, "File", IOConnectionInfo.FromPath(path));
            }

            KeePassage.PendingKeys.Add(key.result);
            return key;
        }

        static IUserKey ToUserKey(byte[] masterKey)
        {
            return new KcpCustomKey("age", (byte[])masterKey.Clone(), false);
        }

        /// <summary>
        /// Returns whether this key's identity opens a database file as the plugin does, from only what is in it.
        /// </summary>
        public bool Opens(string path)
        {
            byte[] keyDotAge = Databases.ReadKeyDotAge(path);
            byte[] masterKey = keyDotAge == null ? null : KeePassage.DecryptKey(keyDotAge, Identity);
            return masterKey != null && Databases.Opens(path, Databases.Key(ToUserKey(masterKey)));
        }

        /// <summary>Returns whether a database file has this key's key.age, byte for byte.</summary>
        public bool IsIn(string path)
        {
            return Databases.ReadKeyDotAge(path)?.SequenceEqual(KeyDotAge) == true;
        }

        /// <summary>Returns whether the Tools menu would export this key's key.age.</summary>
        public bool IsExportedFor(KeePassLib.PwDatabase database)
        {
            return KeePassage.GetKeyToExport(database)?.SequenceEqual(KeyDotAge) == true;
        }
    }
}
