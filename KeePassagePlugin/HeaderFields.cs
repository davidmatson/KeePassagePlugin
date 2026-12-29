using KeePassLib;
using KeePassLib.Utility;

namespace KeePassagePlugin
{
    /// <summary>What the plugin keeps in a database's header, which anyone who has the file can read.</summary>
    static class HeaderFields
    {
        const string keyDotAgeFieldName = "key.age";

        /// <summary>Returns the master key, encrypted with age, or null.</summary>
        public static byte[] ReadKeyDotAge(PwDatabase database)
        {
            return database.PublicCustomData.GetByteArray(keyDotAgeFieldName);
        }

        /// <param name="database">The database.</param>
        /// <param name="keyDotAge">The master key, encrypted with age, or null to remove it.</param>
        public static void WriteKeyDotAge(PwDatabase database, byte[] keyDotAge)
        {
            if (keyDotAge == null)
            {
                database.PublicCustomData.Remove(keyDotAgeFieldName);
            }
            else if (!MemUtil.ArraysEqual(keyDotAge, ReadKeyDotAge(database)))
            {
                database.PublicCustomData.SetByteArray(keyDotAgeFieldName, keyDotAge);
            }
        }
    }
}
