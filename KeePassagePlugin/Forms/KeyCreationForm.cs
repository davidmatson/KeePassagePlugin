using AgeSharp;
using KeePass;
using KeePass.Resources;
using KeePass.UI;
using KeePassLib.Cryptography;
using KeePassLib.Keys;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    public partial class KeyCreationForm : Form
    {
        readonly PwInputControlGroup passphraseInputControlGroup = new PwInputControlGroup();
        readonly IOConnectionInfo ioInfo;
        readonly IKeyCreationFormResultProvider resultProvider;
        KeyCreationFormResult result;

        internal KeyCreationForm(IOConnectionInfo ioInfo, IKeyCreationFormResultProvider resultProvider)
        {
            this.ioInfo = ioInfo;
            this.resultProvider = resultProvider;

            InitializeComponent();

            SecureTextBoxEx.InitEx(ref passphraseSecureTextBox);
            SecureTextBoxEx.InitEx(ref confirmPasphraseSecureTextBox);

            Text += " - " + ioInfo.Path;
        }

        internal static KeyCreationFormResult ShowDialogTyped(IOConnectionInfo ioInfo,
            IKeyCreationFormResultProvider resultProvider)
        {
            KeyCreationForm form = new KeyCreationForm(ioInfo, resultProvider);
            var _ = form.ShowDialog();
            return form.result;
        }

        ValidationResult ValidateMasterPassword(byte[] password, int textLength)
        {
            uint minLength = Program.Config.Security.MasterPassword.MinimumLength;

            if (textLength < minLength)
            {
                return ValidationResult.CreateInvalid(KPRes.MasterPasswordMinLengthFailed.Replace(@"{PARAM}",
                    minLength.ToString()));
            }

            uint minQuality = Program.Config.Security.MasterPassword.MinimumQuality;
            uint quality = QualityEstimation.EstimatePasswordBits(password);

            if (quality < minQuality)
            {
                return ValidationResult.CreateInvalid(KPRes.MasterPasswordMinQualityFailed.Replace(@"{PARAM}",
                    minQuality.ToString()));
            }

            string error = Program.KeyValidatorPool.Validate(password, KeyValidationType.MasterPassword);

            if (error != null)
            {
                return ValidationResult.CreateInvalid(error);
            }

            if (textLength == 0)
            {
                return ValidationResult.CreateInvalid("The passphrase can't be empty.");
            }

            const uint QualityBitsWeak = 79;

            if (quality <= QualityBitsWeak)
            {
                string prompt = KPRes.MasterPasswordWeak + MessageService.NewParagraph + KPRes.MasterPasswordConfirm;

                if (!MessageService.AskYesNo(prompt, null, false, MessageBoxIcon.Warning))
                {
                    return ValidationResult.CreateInvalid();
                }
            }

            return ValidationResult.CreateValid();
        }

        byte[] GetValidatedPassphrase()
        {
            try
            {
                byte[] passphrase = passphraseSecureTextBox.TextEx.ReadUtf8();

                if (!passphraseInputControlGroup.ValidateData(true))
                {
                    return null;
                }

                ValidationResult validationResult = ValidateMasterPassword(passphrase,
                    passphraseSecureTextBox.TextLength);

                if (!validationResult.IsValid)
                {
                    if (validationResult.Error != null)
                    {
                        MessageService.ShowWarning(validationResult.Error);
                    }

                    return null;
                }

                return passphrase;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(exception);
                return null;
            }
        }

        void KeyCreationForm_Load(object sender, EventArgs e)
        {
            passphraseInputControlGroup.Attach(passphraseSecureTextBox, hidePassphraseCheckBox, confirmPassphraseLabel,
                confirmPasphraseSecureTextBox, estimatedQualityLabel, passphraseQualityProgressBar,
                passphraseQualityLabel, toolTip, this, true, bSecureDesktopMode: false);
        }

        void okButton_Click(object sender, EventArgs e)
        {
            byte[] passphrase = GetValidatedPassphrase();

            if (passphrase == null)
            {
                DialogResult = DialogResult.None;
                result = null;
                return;
            }

            try
            {
                using (Passphrase recipient = Passphrase.FromUtf8(passphrase))
                {
                    result = resultProvider.Create(recipient);
                }
            }
            finally
            {
                MemUtil.ZeroByteArray(passphrase);
            }
        }

        void cancelButton_Click(object sender, EventArgs e)
        {
            result = null;
        }
    }
}
