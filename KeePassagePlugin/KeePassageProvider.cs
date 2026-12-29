using KeePass.Plugins;
using KeePassagePlugin.Forms;
using KeePassLib;
using KeePassLib.Keys;
using KeePassLib.Utility;
using System;

namespace KeePassagePlugin
{
    class KeePassageProvider : KeyProvider
    {
        const string keyDotAgeFieldName = "key.age";

        readonly IPluginHost host;
        byte[] keyDotAge;

        public override string Name => "age";

        public KeePassageProvider(IPluginHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
        }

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

                keyDotAge = result.EncryptedMasterKey;
                return result.MasterKey;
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

        public void SaveIfNeeded()
        {
            if (keyDotAge == null)
            {
                return;
            }

            PwDatabase database = host.Database;
            database.PublicCustomData.SetByteArray(keyDotAgeFieldName, keyDotAge);
            keyDotAge = null;
        }
    }
}
