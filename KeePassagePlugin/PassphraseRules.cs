using KeePass;
using KeePass.Resources;
using KeePassLib.Cryptography;
using KeePassLib.Keys;

namespace KeePassagePlugin
{
    /// <summary>KeePass's rules for master passwords, applied to a passphrase that protects a database.</summary>
    static class PassphraseRules
    {
        /// <summary>Returns why a passphrase isn't allowed, or null if it is.</summary>
        public static string FindProblem(byte[] passphrase, int textLength)
        {
            uint minLength = Program.Config.Security.MasterPassword.MinimumLength;

            if (textLength < minLength)
            {
                return KPRes.MasterPasswordMinLengthFailed.Replace(@"{PARAM}", minLength.ToString());
            }

            uint minQuality = Program.Config.Security.MasterPassword.MinimumQuality;

            if (QualityEstimation.EstimatePasswordBits(passphrase) < minQuality)
            {
                return KPRes.MasterPasswordMinQualityFailed.Replace(@"{PARAM}", minQuality.ToString());
            }

            return Program.KeyValidatorPool.Validate(passphrase, KeyValidationType.MasterPassword) ??
                (textLength == 0 ? "The passphrase can't be empty." : null);
        }

        /// <summary>Returns whether a passphrase that is allowed is still one to warn about.</summary>
        public static bool IsWeak(byte[] passphrase)
        {
            const uint QualityBitsWeak = 79;
            return QualityEstimation.EstimatePasswordBits(passphrase) <= QualityBitsWeak;
        }
    }
}
