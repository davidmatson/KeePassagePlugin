using KeePassagePlugin.Forms;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.Linq;

namespace KeePassagePlugin
{
    class KeePassageProvider : KeyProvider
    {
        // Keys created by GetKey that have not yet been written to a database header. Each is matched to
        // the database being saved by its master key, not by which document happens to be active, so the
        // encrypted key can never be written into the wrong database.
        readonly List<KeyCreationFormResult> pendingKeys = new List<KeyCreationFormResult>();

        public override string Name => "age";

        public override byte[] GetKey(KeyProviderQueryContext ctx)
        {
            if (ctx.CreatingNewKey)
            {
                KeyCreationFormResult result = KeyCreationForm.ShowDialogTyped(ctx.DatabaseIOInfo,
                    new KeyCreationFormResultProvider());

                if (result == null)
                {
                    return null;
                }

                result.File = ctx.DatabaseIOInfo;
                pendingKeys.Add(result);
                // Return a copy, since the caller may zero the array it receives.
                return (byte[])result.MasterKey.Clone();
            }
            else
            {
                PwDatabase database = PwDatabase.LoadHeader(ctx.DatabaseIOInfo);
                HeaderFields fields = HeaderFields.Read(database);
                byte[] keyDotAge = fields.KeyDotAge;

                if (keyDotAge == null)
                {
                    MessageService.ShowWarning(ctx.DatabasePath,
                        "This database does not contain an age-encrypted key, so it was not protected " +
                        "using the age key provider. Choose a different key source.");
                    return null;
                }

                var resultProvider = new KeyPromptFormResultProvider(keyDotAge);

                if (AgeHeaderInspector.IsPassphraseProtected(keyDotAge))
                {
                    KeyPromptFormResult passphraseResult = KeyPromptForm.ShowDialogTyped(ctx.DatabaseIOInfo,
                        resultProvider);
                    return passphraseResult?.MasterKey;
                }

                KeyPromptFormResult result = IdentitiesPromptForm.ShowDialogTyped(ctx.DatabaseIOInfo,
                    resultProvider,
                    IdentitySourceStore.Load(ctx.DatabaseIOInfo, EmbeddedIdentities.Parse(fields.Identities)),
                    out IReadOnlyList<IdentitySource> sources);

                if (result == null)
                {
                    return null;
                }

                IdentitySourceStore.Save(ctx.DatabaseIOInfo, sources);
                return result.MasterKey;
            }
        }

        public override bool DirectKey => true;

        public override bool Exclusive => true;

        public override bool GetKeyMightShowGui => true;

        /// <summary>
        /// Puts the encrypted key of a master key that has just been created, and the identities chosen to be stored
        /// with it, in the database that is about to be saved with it.
        /// </summary>
        public void AttachPendingKey(PwDatabase database)
        {
            AttachKey(database, database?.IOConnectionInfo, key => true);
        }

        /// <summary>
        /// The same for a file that isn't the database's own but a copy, exported with a master key created for it.
        /// KeePass only gives the database that master key while it exports.
        /// </summary>
        /// <param name="database">The database.</param>
        /// <param name="file">The file that is about to be written, which may be any.</param>
        public void AttachExportedKey(PwDatabase database, IOConnectionInfo file)
        {
            AttachKey(database, file,
                key => string.Equals(key.File?.Path, file.Path, StringComparison.OrdinalIgnoreCase));
        }

        void AttachKey(PwDatabase database, IOConnectionInfo file, Predicate<KeyCreationFormResult> isCandidate)
        {
            if (pendingKeys.Count == 0 || database == null || database.MasterKey == null)
            {
                return;
            }

            KcpCustomKey customKey = database.MasterKey.GetUserKey(typeof(KcpCustomKey)) as KcpCustomKey;

            if (customKey == null || customKey.Name != Name)
            {
                return;
            }

            byte[] keyData = customKey.KeyData.ReadData();

            try
            {
                KeyCreationFormResult match = pendingKeys.Find(p => isCandidate(p) &&
                    MemUtil.ArraysEqual(p.MasterKey, keyData));

                if (match == null)
                {
                    return;
                }

                new HeaderFields(match.EncryptedMasterKey, match.EmbeddedIdentities).Write(database);

                if (match.IdentitySources != null && match.IdentitySources.Count > 0)
                {
                    IdentitySourceStore.Save(file, match.IdentitySources);
                }

                pendingKeys.Remove(match);
                MemUtil.ZeroByteArray(match.MasterKey);
            }
            finally
            {
                MemUtil.ZeroByteArray(keyData);
            }
        }

        /// <summary>
        /// Deletes the encrypted age key, and the identities stored with it, from a database whose master key no longer
        /// has one. They can also have come from another database, since KeePass copies them when it merges that
        /// database into this one.
        /// </summary>
        /// <param name="database">The database.</param>
        /// <param name="masterKeyChosen">Whether the user has just chosen the master key, rather than opened the
        /// database with it.</param>
        public void RemoveStaleKey(PwDatabase database, bool masterKeyChosen)
        {
            if (database == null || database.MasterKey == null)
            {
                return;
            }

            List<IUserKey> userKeys = database.MasterKey.UserKeys.ToList();

            if (userKeys.Any(key => key is KcpCustomKey customKey && customKey.Name == Name))
            {
                return;
            }

            // An age key, once decrypted, also opens its database as a key file on its own. That looks like any
            // other key file, and deleting the encrypted key then would lock out whoever has only that.
            if (!masterKeyChosen && userKeys.Count == 1 && !(userKeys[0] is KcpPassword))
            {
                return;
            }

            HeaderFields.Remove(database);
        }
    }
}
