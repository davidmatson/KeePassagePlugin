using KeePassagePlugin.Forms;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;

namespace KeePassagePlugin
{
    class KeePassageProvider : KeyProvider
    {
        const string keyDotAgeFieldName = "key.age";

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

                pendingKeys.Add(result);
                // Return a copy, since the caller may zero the array it receives.
                return (byte[])result.MasterKey.Clone();
            }
            else
            {
                PwDatabase database = PwDatabase.LoadHeader(ctx.DatabaseIOInfo);
                byte[] keyDotAge = database.PublicCustomData.GetByteArray(keyDotAgeFieldName);

                if (keyDotAge == null)
                {
                    MessageService.ShowWarning(ctx.DatabasePath,
                        "This database does not contain an age-encrypted key, so it was not protected " +
                        "using the age key provider. Choose a different key source.");
                    return null;
                }

                KeyPromptFormResult result = KeyPromptForm.ShowDialogTyped(ctx.DatabaseIOInfo,
                    new KeyPromptFormResultProvider(keyDotAge));

                if (result == null)
                {
                    return null;
                }

                return result.MasterKey;
            }
        }

        public override bool DirectKey => true;

        public override bool Exclusive => true;

        public override bool GetKeyMightShowGui => true;

        /// <summary>
        /// Puts the encrypted key of a master key that has just been created in the database that is about to be
        /// saved with it.
        /// </summary>
        public void AttachPendingKey(PwDatabase database)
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
                KeyCreationFormResult match = pendingKeys.Find(p => MemUtil.ArraysEqual(p.MasterKey, keyData));

                if (match == null)
                {
                    return;
                }

                database.PublicCustomData.SetByteArray(keyDotAgeFieldName, match.EncryptedMasterKey);
                pendingKeys.Remove(match);
                MemUtil.ZeroByteArray(match.MasterKey);
            }
            finally
            {
                MemUtil.ZeroByteArray(keyData);
            }
        }
    }
}
