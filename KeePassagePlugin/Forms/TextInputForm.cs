using System.Drawing;
using System.Windows.Forms;

namespace KeePassagePlugin.Forms
{
    /// <summary>A small dialog that asks for one line (or several lines) of text.</summary>
    sealed class TextInputForm : Form
    {
        readonly TextBox textBox = new TextBox();

        TextInputForm(string title, string prompt, bool multiline, bool secret)
        {
            SuspendLayout();
            Text = title;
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
                Text = prompt,
                AutoSize = true,
                MaximumSize = new Size(500, 0),
                Margin = new Padding(0, 0, 0, 6),
            };

            textBox.Width = 500;
            textBox.Margin = new Padding(0);
            textBox.UseSystemPasswordChar = secret;

            if (multiline)
            {
                textBox.Multiline = true;
                textBox.AcceptsReturn = true;
                textBox.ScrollBars = ScrollBars.Vertical;
                textBox.WordWrap = false;
                textBox.Height = 120;
                textBox.Font = new Font(FontFamily.GenericMonospace, Font.Size);
            }

            Button okButton = new Button { Text = "OK", DialogResult = DialogResult.OK };
            Button cancelButton = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel };

            FlowLayoutPanel buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 10, 0, 0),
            };
            buttons.Controls.Add(cancelButton);
            buttons.Controls.Add(okButton);

            TableLayoutPanel layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Location = new Point(10, 10),
            };
            layout.Controls.Add(label);
            layout.Controls.Add(textBox);
            layout.Controls.Add(buttons);
            Controls.Add(layout);

            // In a multiline box Enter inserts a new line, so only Escape is wired up there.
            AcceptButton = multiline ? null : okButton;
            CancelButton = cancelButton;
            ResumeLayout(false);
            PerformLayout();
        }

        /// <summary>Shows the dialog and returns the text entered, or null if it was cancelled.</summary>
        public static string Ask(IWin32Window owner, string title, string prompt, bool multiline = false,
            bool secret = false)
        {
            using (TextInputForm form = new TextInputForm(title, prompt, multiline, secret))
            {
                return form.ShowDialog(owner) == DialogResult.OK ? form.textBox.Text : null;
            }
        }
    }
}
