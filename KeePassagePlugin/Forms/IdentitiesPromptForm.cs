using AgeSharp;
using KeePass.UI;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    /// <summary>Asks which age identities (identity files or plugins) to use to open a database.</summary>
    sealed class IdentitiesPromptForm : Form
    {
        readonly IKeyPromptFormResultProvider resultProvider;
        readonly ListBox sourcesListBox = new ListBox();
        readonly Button removeButton;
        readonly Button moveUpButton;
        readonly Button moveDownButton;
        KeyPromptFormResult result;

        IdentitiesPromptForm(IOConnectionInfo ioInfo, IKeyPromptFormResultProvider resultProvider,
            IEnumerable<IdentitySource> initialSources)
        {
            this.resultProvider = resultProvider;

            SuspendLayout();
            Text = "Enter Master Key - " + ioInfo.Path;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoScaleDimensions = new SizeF(6F, 13F); // Of the font that the sizes here are for.
            AutoScaleMode = AutoScaleMode.Font;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            Label label = new Label
            {
                Text = "Identities to try, in order (identity files, plugins by name, or stored in this database):",
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 6),
            };

            sourcesListBox.Size = new Size(520, 130);
            sourcesListBox.Margin = new Padding(0);
            sourcesListBox.HorizontalScrollbar = true;
            sourcesListBox.SelectedIndexChanged += (s, e) => UpdateButtons();

            foreach (IdentitySource source in initialSources)
            {
                sourcesListBox.Items.Add(source);
            }

            Button addFileButton = CreateSideButton("Add Identity &File...", AddFile);
            Button addPluginButton = CreateSideButton("Add &Plugin...", AddPlugin);
            removeButton = CreateSideButton("&Remove", Remove);
            moveUpButton = CreateSideButton("Move &Up", () => MoveSelected(-1));
            moveDownButton = CreateSideButton("Move &Down", () => MoveSelected(1));

            FlowLayoutPanel sideButtons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(6, 0, 0, 0),
            };
            sideButtons.Controls.AddRange(new Control[]
                { addFileButton, addPluginButton, removeButton, moveUpButton, moveDownButton });

            Button okButton = new Button { Text = "OK", DialogResult = DialogResult.OK };
            okButton.Click += OkButton_Click;
            Button cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };

            FlowLayoutPanel bottomButtons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 10, 0, 0),
            };
            bottomButtons.Controls.Add(cancelButton);
            bottomButtons.Controls.Add(okButton);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                ColumnCount = 2,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(10, 10),
            };
            layout.Controls.Add(label, 0, 0);
            layout.SetColumnSpan(label, 2);
            layout.Controls.Add(sourcesListBox, 0, 1);
            layout.Controls.Add(sideButtons, 1, 1);
            layout.Controls.Add(bottomButtons, 0, 2);
            layout.SetColumnSpan(bottomButtons, 2);
            Controls.Add(layout);

            AcceptButton = okButton;
            CancelButton = cancelButton;
            ResumeLayout(false);
            PerformLayout();

            if (sourcesListBox.Items.Count > 0)
            {
                sourcesListBox.SelectedIndex = 0;
            }

            UpdateButtons();
        }

        /// <summary>The identity sources in the order the user left them.</summary>
        IReadOnlyList<IdentitySource> Sources => sourcesListBox.Items.Cast<IdentitySource>().ToList();

        internal static KeyPromptFormResult ShowDialogTyped(IOConnectionInfo ioInfo,
            IKeyPromptFormResultProvider resultProvider, IEnumerable<IdentitySource> initialSources,
            out IReadOnlyList<IdentitySource> sources)
        {
            using (IdentitiesPromptForm form = new IdentitiesPromptForm(ioInfo, resultProvider, initialSources))
            {
                form.ShowDialog();
                sources = form.Sources;
                return form.result;
            }
        }

        static Button CreateSideButton(string text, Action onClick)
        {
            Button button = new Button { Text = text, Width = 130, Margin = new Padding(0, 0, 0, 4) };
            button.Click += (s, e) => onClick();
            return button;
        }

        void UpdateButtons()
        {
            int index = sourcesListBox.SelectedIndex;
            // One that is stored in the database would be back the next time, and until then couldn't be added again.
            removeButton.Enabled = index != -1 &&
                ((IdentitySource)sourcesListBox.SelectedItem).Kind != IdentitySourceKind.Embedded;
            moveUpButton.Enabled = index > 0;
            moveDownButton.Enabled = index != -1 && index + 1 < sourcesListBox.Items.Count;
        }

        void AddSource(IdentitySource source)
        {
            if (!sourcesListBox.Items.Contains(source))
            {
                sourcesListBox.Items.Add(source);
            }

            sourcesListBox.SelectedItem = source;
        }

        void AddFile()
        {
            OpenFileDialogEx dialog = UIUtil.CreateOpenFileDialog("Add Identity File", "All Files (*.*)|*.*", 1,
                null, false, "KeePassageIdentityFile");

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                AddSource(IdentitySource.FromFile(dialog.FileName));
            }
        }

        void AddPlugin()
        {
            IdentitySource source = AskForPlugin(this);

            if (source != null)
            {
                AddSource(source);
            }
        }

        /// <summary>
        /// Asks for the name of a plugin to use by name (like age -j NAME). Returns null if the user cancels or
        /// enters an invalid name (after saying so).
        /// </summary>
        internal static IdentitySource AskForPlugin(IWin32Window owner)
        {
            string name = TextInputForm.Ask(owner, "Add Plugin",
                "Plugin name (the part after age-plugin-), for plugins that work with age -j NAME. " +
                "For a YubiKey, add the identity file from age-plugin-yubikey --identity instead.");

            if (name == null)
            {
                return null;
            }

            // The library runs a plugin by the lowercase form of its name.
            name = name.Trim().ToLowerInvariant();

            if (name.StartsWith("age-plugin-", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring("age-plugin-".Length);
            }

            try
            {
                return IdentitySource.FromPlugin(name);
            }
            catch (FormatException)
            {
                MessageService.ShowWarning("Plugin names may only contain letters, digits, and the characters + - . _");
                return null;
            }
        }

        void Remove()
        {
            int index = sourcesListBox.SelectedIndex;

            if (index == -1)
            {
                return;
            }

            sourcesListBox.Items.RemoveAt(index);
            sourcesListBox.SelectedIndex = Math.Min(index, sourcesListBox.Items.Count - 1);
            UpdateButtons();
        }

        void MoveSelected(int offset)
        {
            int index = sourcesListBox.SelectedIndex;
            int newIndex = index + offset;

            if (index == -1 || newIndex < 0 || newIndex >= sourcesListBox.Items.Count)
            {
                return;
            }

            object item = sourcesListBox.Items[index];
            sourcesListBox.Items.RemoveAt(index);
            sourcesListBox.Items.Insert(newIndex, item);
            sourcesListBox.SelectedIndex = newIndex;
            UpdateButtons();
        }

        void OkButton_Click(object sender, EventArgs e)
        {
            if (sourcesListBox.Items.Count == 0)
            {
                MessageService.ShowWarning("Add at least one identity file or plugin.");
                DialogResult = DialogResult.None;
                return;
            }

            using (PluginCallbacks callbacks = new PluginCallbacks(this))
            {
                var errors = new List<string>();
                IIdentity[] identities = Sources
                    .Select(source => new FailureTolerantIdentity(source.CreateIdentity(callbacks, this),
                        source.ToString(), errors, callbacks))
                    .ToArray();
                Cursor = Cursors.WaitCursor;

                try
                {
                    result = callbacks.Run(() => resultProvider.Create(identities));
                }
                catch (NoIdentityMatchException)
                {
                    string message = "None of these identities can decrypt this database's key.";

                    if (errors.Count > 0)
                    {
                        message += MessageService.NewParagraph + "Problems:" + MessageService.NewLine +
                            string.Join(MessageService.NewLine, errors);
                    }

                    MessageService.ShowWarning(message);
                    DialogResult = DialogResult.None;
                }
                catch (OperationCanceledException)
                {
                    DialogResult = DialogResult.None;
                }
                catch (Exception exception)
                {
                    MessageService.ShowWarning(exception.Message);
                    DialogResult = DialogResult.None;
                }
                finally
                {
                    Cursor = Cursors.Default;

                    foreach (IIdentity identity in identities)
                    {
                        identity.Dispose();
                    }
                }
            }
        }
    }
}
