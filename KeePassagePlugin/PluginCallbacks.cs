using AgeSharp;
using KeePassagePlugin.Forms;
using KeePassLib.Utility;
using System;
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

        readonly Form owner;
        Form messageForm;
        Label messageLabel;
        string messagePlugin;
        bool running;
        volatile bool cancelled;
        volatile CancellationTokenSource cancellation = new CancellationTokenSource();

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
            return Ask(prompt, secret: true)?.ToCharArray();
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
                        ". If it uses a security key, you may need to touch it.");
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
