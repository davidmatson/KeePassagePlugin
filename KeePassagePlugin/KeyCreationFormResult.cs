using KeePassLib.Serialization;

namespace KeePassagePlugin
{
    class KeyCreationFormResult
    {
        public byte[] MasterKey;
        public byte[] EncryptedMasterKey;

        /// <summary>The database file that the key was created for.</summary>
        public IOConnectionInfo File;
    }
}
