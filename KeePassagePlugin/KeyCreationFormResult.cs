using KeePassLib.Serialization;
using System.Collections.Generic;

namespace KeePassagePlugin
{
    class KeyCreationFormResult
    {
        public byte[] MasterKey;
        public byte[] EncryptedMasterKey;

        /// <summary>The identities to store in the database, as <see cref="KeePassagePlugin.EmbeddedIdentities"/>
        /// formats them, or null.</summary>
        public byte[] EmbeddedIdentities;

        /// <summary>The database file that the key was created for.</summary>
        public IOConnectionInfo File;

        /// <summary>Identity sources to remember for opening the database later, if any.</summary>
        public IReadOnlyList<IdentitySource> IdentitySources;
    }
}
