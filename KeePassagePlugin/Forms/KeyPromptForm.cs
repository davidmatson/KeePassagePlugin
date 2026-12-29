using AgeSharp;
using KeePass.UI;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    public partial class KeyPromptForm : Form
    {
        readonly IOConnectionInfo ioInfo;
        readonly IKeyPromptFormResultProvider resultProvider;
        KeyPromptFormResult result;

        internal KeyPromptForm(IOConnectionInfo ioInfo, IKeyPromptFormResultProvider resultProvider)
        {
            this.ioInfo = ioInfo;
            this.resultProvider = resultProvider;

            InitializeComponent();

            SecureTextBoxEx.InitEx(ref passphraseSecureTextBox);
            Text += " - " + ioInfo.Path;
        }

        internal static KeyPromptFormResult ShowDialogTyped(IOConnectionInfo ioInfo,
            IKeyPromptFormResultProvider resultProvider)
        {
            KeyPromptForm form = new KeyPromptForm(ioInfo, resultProvider);
            var _ = form.ShowDialog();
            return form.result;
        }

        void okButton_Click(object sender, EventArgs e)
        {
            byte[] passphrase = passphraseSecureTextBox.TextEx.ReadUtf8();

            try
            {
                using (Passphrase identity = Passphrase.FromUtf8(passphrase))
                {
                    result = resultProvider.Create(identity);
                }
            }
            catch (NoIdentityMatchException exception) when (exception.IsIncorrectPassphrase)
            {
                MessageService.ShowWarning("The passphrase is incorrect.");
                DialogResult = DialogResult.None;
            }
            catch (Exception exception)
            {
                MessageService.ShowWarning(exception);
                DialogResult = DialogResult.None;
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
