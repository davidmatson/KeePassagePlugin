using AgeSharp;
using KeePassagePlugin.Forms;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    /// <summary>
    /// Shows prompts from age plugins (such as "touch your YubiKey" or a PIN request) in Windows dialogs. The
    /// library calls these methods on the thread that <see cref="Run"/> does its work on, or on a timer thread.
    /// </summary>
    sealed class PluginCallbacks : IPluginCallbacks, IDisposable
    {
        const string title = "age plugin";

        /// <summary>
        /// How the library's message starts if a plugin couldn't decrypt. If the plugin didn't find its security key,
        /// or the PIN was wrong, that is an "identity error" instead.
        /// </summary>
        const string decryptionFailure = "plugin stanza error: ";

        readonly Form owner;
        Form messageForm;
        Label messageLabel;
        string messagePlugin;
        bool running;
        volatile bool cancelled;
        volatile CancellationTokenSource cancellation = new CancellationTokenSource();

        // For TryUnwrap: the last secret that the plugin was given, and what it was asked for with.
        bool keepsSecret;
        bool reusesSecret;
        char[] secret;
        string secretPrompt;

        public PluginCallbacks(Form owner)
        {
            this.owner = owner;
        }

        /// <summary>
        /// Runs an age operation that may run plugins. Call this on the UI thread, which stays free to show the
        /// plugins' prompts.
        /// </summary>
        /// <exception cref="OperationCanceledException">The user cancelled a prompt, or a plugin.</exception>
        public T Run<T>(Func<T> operation)
        {
            cancelled = false;
            cancellation = new CancellationTokenSource();
            running = true;

            try
            {
                T result = UiThread.RunInBackground(owner, operation);
                ThrowIfCancelled();
                return result;
            }
            catch (Exception) when (cancelled)
            {
                throw new OperationCanceledException();
            }
            finally
            {
                running = false;
                HideMessage();
            }
        }

        /// <summary>
        /// Throws if the user has cancelled. The library doesn't pass on that a plugin's prompt was cancelled: it only
        /// tells the plugin that the prompt failed, and what the plugin then does (usually report an error) is up to
        /// it.
        /// </summary>
        /// <exception cref="OperationCanceledException">The user cancelled a prompt, or a plugin.</exception>
        public void ThrowIfCancelled()
        {
            if (cancelled)
            {
                throw new OperationCanceledException();
            }
        }

        /// <summary>
        /// Has an identity unwrap a file key. If it is a plugin's and the plugin can't decrypt, the user may have it
        /// try again, without entering the PIN again.
        /// </summary>
        /// <remarks>
        /// A security key on an NFC reader takes being there as its touch, but only for some seconds (15 for a YubiKey)
        /// after the reader powers it up. That is before age-plugin-yubikey asks for the PIN, so that entering it may
        /// take too long.
        /// </remarks>
        public bool TryUnwrap(IIdentity identity, IReadOnlyList<Stanza> stanzas, Span<byte> fileKey)
        {
            if (!(identity is PluginIdentity))
            {
                return identity.TryUnwrap(stanzas, fileKey);
            }

            keepsSecret = true;

            try
            {
                while (true)
                {
                    try
                    {
                        return identity.TryUnwrap(stanzas, fileKey);
                    }
                    catch (AgePluginException exception) when (!cancelled &&
                        exception.Message.StartsWith(decryptionFailure, StringComparison.Ordinal))
                    {
                        if (!AskToRetry(exception.Message))
                        {
                            throw;
                        }

                        reusesSecret = secret != null;
                    }
                }
            }
            finally
            {
                keepsSecret = false;
                reusesSecret = false;
                KeepSecret(null, null);
            }
        }

        bool AskToRetry(string problem)
        {
            string question = problem + MessageService.NewParagraph + "The security key may not have been touched in " +
                "time. If it is on an NFC reader, lift it off, put it back, and then choose Yes. If it is plugged " +
                "in, choose Yes, and touch it when it blinks." + MessageService.NewParagraph + "Try again?" +
                (secret != null ? " You don't have to enter the PIN again." : string.Empty);

            return UiThread.Invoke(owner, () =>
            {
                ThrowIfCancelled();
                HideMessage();
                return MessageService.AskYesNo(question, title);
            });
        }

        void KeepSecret(char[] value, string prompt)
        {
            if (secret != null)
            {
                Array.Clear(secret, 0, secret.Length);
            }

            secret = value;
            secretPrompt = prompt;
        }

        /// <summary>Ends the plugin that is running, once the user cancels it.</summary>
        public CancellationToken CancellationToken => cancellation.Token;

        void Cancel()
        {
            cancelled = true;
            HideMessage();
            cancellation.Cancel();
        }

        public void DisplayMessage(string plugin, string message)
        {
            UiThread.Invoke(owner, () =>
            {
                ThrowIfCancelled(); // On the UI thread, where the user cancels, so that nothing is shown after that.
                ShowMessage(plugin, message);
                return true;
            });
        }

        public string RequestValue(string plugin, string prompt)
        {
            return Ask(prompt, secret: false);
        }

        public char[] RequestSecret(string plugin, string prompt)
        {
            // Only once for each time that it is tried again: if the plugin asks again, there is something wrong with
            // it, and sending a wrong PIN repeatedly would block the security key. The prompt that it was entered for
            // may have started with what was wrong with the one before, such as that it was too short.
            bool reuses = reusesSecret && secretPrompt.EndsWith(prompt, StringComparison.Ordinal);
            reusesSecret = false;

            if (reuses)
            {
                return (char[])secret.Clone(); // The library clears what it is given.
            }

            char[] value = Ask(prompt, secret: true)?.ToCharArray();

            if (keepsSecret)
            {
                KeepSecret((char[])value?.Clone(), prompt);
            }

            return value;
        }

        string Ask(string prompt, bool secret)
        {
            string value = UiThread.Invoke(owner, () =>
            {
                ThrowIfCancelled(); // A plugin may ask again after being told that its prompt failed.
                HideMessage();
                return TextInputForm.Ask(owner, title, prompt, multiline: false, secret: secret);
            });

            if (value == null)
            {
                cancelled = true;
            }

            return value;
        }

        public bool Confirm(string plugin, string message, string yes, string no)
        {
            return UiThread.Invoke(owner, () =>
            {
                ThrowIfCancelled();
                HideMessage();

                if (no == null)
                {
                    MessageService.ShowInfo(message);
                    return true;
                }

                return MessageService.AskYesNo(message + MessageService.NewParagraph + "Yes: " + yes +
                    MessageService.NewLine + "No: " + no, title);
            });
        }

        public void Waiting(string plugin)
        {
            // Called on a timer thread. The plugin may be done by the time the UI thread gets to this.
            owner?.BeginInvoke(new Action(() =>
            {
                bool hasMessage = messageForm != null && messageForm.Visible && messagePlugin == plugin;

                // The plugin's own message says more than this one, so leave it if there is one.
                if (running && !cancelled && !hasMessage)
                {
                    ShowMessage(plugin, "Waiting for age-plugin-" + plugin +
                        ". If it uses a security key, you may need to touch it, or to hold it to the NFC reader.");
                }
            }));
        }

        void ShowMessage(string plugin, string message)
        {
            // Plugins expect messages to be shown without blocking (for example, "waiting for touch" is
            // followed by the plugin waiting for the touch), so this uses a modeless window rather than a
            // message box.
            if (messageForm == null || messageForm.IsDisposed)
            {
                messageLabel = new Label
                {
                    AutoSize = true,
                    MaximumSize = new Size(400, 0),
                    Margin = new Padding(0),
                };

                // Escape and a click press it, but it never has the focus, so Enter doesn't: a YubiKey that is
                // touched when nothing waits for it types a code and Enter.
                Button cancelButton = new Button
                {
                    Text = "Cancel",
                    TabStop = false,
                    Anchor = AnchorStyles.Right,
                    Margin = new Padding(0, 16, 0, 0),
                };
                cancelButton.Click += (s, e) => Cancel();

                TableLayoutPanel layout = new TableLayoutPanel
                {
                    ColumnCount = 1,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Location = new Point(16, 16),
                };
                layout.Controls.Add(messageLabel);
                layout.Controls.Add(cancelButton);

                messageForm = new Form
                {
                    Text = title,
                    FormBorderStyle = FormBorderStyle.FixedDialog,
                    ControlBox = false,
                    ShowInTaskbar = false,
                    StartPosition = FormStartPosition.CenterParent,
                    AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink,
                    Padding = new Padding(16),
                    CancelButton = cancelButton,
                };
                messageForm.Controls.Add(layout);
                // Only now, since this scales what is in the window then. The sizes above are for a font of this size.
                messageForm.AutoScaleDimensions = new SizeF(6F, 13F);
                messageForm.AutoScaleMode = AutoScaleMode.Font;
                messageForm.FormClosing += (s, e) =>
                {
                    if (e.CloseReason == CloseReason.UserClosing) // Alt+F4
                    {
                        e.Cancel = true;
                        Cancel();
                    }
                };
            }

            messagePlugin = plugin;
            messageLabel.Text = message;

            if (!messageForm.Visible)
            {
                messageForm.ActiveControl = null; // The Cancel button, if it was clicked the last time.
                messageForm.Show(owner);
            }

            messageForm.Refresh();
        }

        void HideMessage()
        {
            if (messageForm != null && !messageForm.IsDisposed)
            {
                messageForm.Hide();
            }
        }

        public void Dispose()
        {
            if (messageForm != null)
            {
                messageForm.Dispose();
                messageForm = null;
            }
        }
    }
}
