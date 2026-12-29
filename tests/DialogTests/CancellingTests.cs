using AgeSharp;
using KeePassagePlugin;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;
using static DialogTests.CreatingTests;
using static DialogTests.Driver;
using static DialogTests.OpeningTests;
using static DialogTests.Results;
using static DialogTests.TestFiles;

namespace DialogTests
{
    /// <summary>Cancelling a plugin that is waiting or hung.</summary>
    static class CancellingTests
    {
        const string message = "MESSAGE please touch your token";

        static void ClickCancel(Form messageForm)
        {
            Native.Click(Find<Button>(messageForm).Single());
        }

        /// <summary>Cancels the first time that the plugin's message shows. The plugin then behaves.</summary>
        static void CancelOnce(Action<Form> cancel)
        {
            bool done = false;
            WhileMessage = form =>
            {
                if (!done)
                {
                    done = true;
                    cancel(form);
                    FakePlugin.Mode = null;
                }
            };
        }

        public static void Opening()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Stopwatch sinceCancel = new Stopwatch();
            Expect(1);
            FakePlugin.Mode = "hang";
            CancelOnce(form =>
            {
                sinceCancel.Start();
                ClickCancel(form);
            });
            BeforeOk = form => form.FormClosed += (s, e) => sinceCancel.Stop();
            Check("cancelling a hung plugin is silent, ends it, and tries nothing else",
                !Opens(key, KpTest, KpTest, FromFile("x.txt")) && Saw(Waited) &&
                FakePlugin.Starts == 1 && FakePlugin.HasEnded());
            Check($"  and doesn't take long ({sinceCancel.ElapsedMilliseconds} ms)",
                sinceCancel.ElapsedMilliseconds > 0 && sinceCancel.ElapsedMilliseconds < 2000);
        }

        public static void OpeningAgain()
        {
            KeyCreationFormResult key = NewKey("kptest");
            bool wasUsable = false;
            Expect(2);
            FakePlugin.Mode = "hang";
            CancelOnce(ClickCancel);
            BeforeOk = form => wasUsable = FakePlugin.Starts == 1 && form.Visible && form.Enabled &&
                Find<ListBox>(form).First().Items.Count == 1;
            Check("after cancelling a plugin, the dialog can be used, and OK opens the database",
                Opens(key, KpTest) && wasUsable && FakePlugin.Starts == 2 && FakePlugin.HasEnded());
        }

        public static void PluginThatDoesNotRead()
        {
            // The header is too big for the pipe, so the library is still sending it when the plugin hangs.
            var recipients = new List<IRecipient> { PluginIdentity.FromPluginName("kptest").Recipient };

            for (int i = 0; i < 100; i++)
            {
                using (X25519Identity identity = X25519Identity.Generate())
                {
                    recipients.Add(identity.Recipient);
                }
            }

            KeyCreationFormResult key = new KeyCreationFormResultProvider().Create(recipients.ToArray());
            Expect(2);
            FakePlugin.Mode = "noread";
            CancelOnce(ClickCancel);
            Check("a plugin that never reads its input can be cancelled too, and tried again",
                Opens(key, KpTest) && Saw(Waited) && FakePlugin.Starts == 2 && FakePlugin.HasEnded());
        }

        public static void Keyboard()
        {
            KeyCreationFormResult key = NewKey("kptest");
            const int ticksToWait = 15;
            int ticks = 0;
            bool survived = false;
            Expect(1);
            FakePlugin.Mode = "msg-hang";
            WhileMessage = form =>
            {
                ticks++;

                if (ticks == 1)
                {
                    Native.Press(form, Keys.Enter);
                    Native.Press(form, Keys.Space);
                }
                else if (ticks == ticksToWait)
                {
                    survived = form.Visible;
                    Native.Press(form, Keys.Escape);
                }
            };
            Check("Escape cancels a waiting plugin, but not Enter, which a touched YubiKey types, or Space",
                !Opens(key, KpTest) && survived && Saw(message) && FakePlugin.HasEnded());

            Expect(1);
            FakePlugin.Mode = "msg-hang";
            CancelOnce(Native.Close);
            Check("Alt+F4 cancels it", !Opens(key, KpTest) && Saw(message) && FakePlugin.HasEnded());

            // The message's window is used again. Its Cancel button must not have the focus from the first time.
            bool cancelledFirst = false;
            ticks = 0;
            survived = false;
            KeyCreationFormResult result = Create(2, form =>
            {
                AddPlugin(form);
                FakePlugin.Mode = "msg-hang";
                WhileMessage = messageForm =>
                {
                    if (!cancelledFirst)
                    {
                        cancelledFirst = true;
                        ClickCancel(messageForm);
                    }
                    else if (FakePlugin.Starts == 2)
                    {
                        ticks++;

                        if (ticks == 1)
                        {
                            Native.Press(messageForm, Keys.Enter);
                        }
                        else if (ticks == ticksToWait)
                        {
                            survived = messageForm.Visible;
                            Native.Press(messageForm, Keys.Escape);
                        }
                    }
                };
            }, "kptest");
            Check("nor does Enter cancel after Cancel was clicked the time before",
                result == null && survived && FakePlugin.Starts == 2 && FakePlugin.HasEnded());
        }

        public static void Creating()
        {
            bool wasUsable = false;
            KeyCreationFormResult key = Create(2, form =>
            {
                AddPlugin(form);
                AddLines(form, RecipientOf("x.txt"));
                FakePlugin.Mode = "hang";
                CancelOnce(ClickCancel);
                BeforeOk = f => wasUsable = FakePlugin.Starts == 1 && f.Visible && f.Enabled && ItemsOf(f).Count == 2;
            }, "kptest");
            Check("creating a key: after cancelling a hung plugin the dialog can be used, and OK creates the key",
                key != null && wasUsable && Saw("PROMPT Plugin name", Waited) && FakePlugin.Starts == 2 &&
                FakePlugin.HasEnded());
            Expect(1);
            Check("  which opens the database", key != null && Opens(key, KpTest));
        }

        public static void AfterPin()
        {
            KeyCreationFormResult key = NewKey("kptest");
            Expect(2, "1234", "1234");
            FakePlugin.Mode = "secret-hang";
            CancelOnce(ClickCancel);
            Check("cancelling after entering a PIN, and then OK, opens the database",
                Opens(key, KpTest) && Saw("PROMPT Enter PIN", Waited) && FakePlugin.HasEnded());
        }
    }
}
