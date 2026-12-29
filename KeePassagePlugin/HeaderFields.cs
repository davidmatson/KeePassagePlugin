using KeePassLib;
using KeePassLib.Utility;

namespace KeePassagePlugin
{
    /// <summary>
    /// What the plugin keeps in a database's header, which anyone who has the file can read. The fields belong to one
    /// master key, so they are only ever written, replaced and removed together.
    /// </summary>
    sealed class HeaderFields
    {
        const string keyDotAgeFieldName = "key.age";
        const string identitiesFieldName = "age.identities";

        /// <param name="keyDotAge">The master key, encrypted with age, or null.</param>
        /// <param name="identities">See <see cref="EmbeddedIdentities"/>. Null if none are stored.</param>
        public HeaderFields(byte[] keyDotAge, byte[] identities)
        {
            KeyDotAge = keyDotAge;
            Identities = identities;
        }

        public byte[] KeyDotAge { get; }

        public byte[] Identities { get; }

        public static HeaderFields Read(PwDatabase database)
        {
            return new HeaderFields(database.PublicCustomData.GetByteArray(keyDotAgeFieldName),
                database.PublicCustomData.GetByteArray(identitiesFieldName));
        }

        public void Write(PwDatabase database)
        {
            Write(database, keyDotAgeFieldName, KeyDotAge);
            Write(database, identitiesFieldName, Identities);
        }

        public static void Remove(PwDatabase database)
        {
            new HeaderFields(null, null).Write(database);
        }

        static void Write(PwDatabase database, string fieldName, byte[] value)
        {
            if (value == null)
            {
                database.PublicCustomData.Remove(fieldName);
            }
            else if (!MemUtil.ArraysEqual(value, database.PublicCustomData.GetByteArray(fieldName)))
            {
                database.PublicCustomData.SetByteArray(fieldName, value);
            }
        }
    }
}
