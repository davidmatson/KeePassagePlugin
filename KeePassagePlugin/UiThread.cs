using System;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    static class UiThread
    {
        /// <summary>
        /// Runs work on another thread and waits for it, ignoring input to the form but keeping the UI thread
        /// handling messages, so that prompts and "waiting" messages can be shown from the work meanwhile.
        /// </summary>
        public static T RunInBackground<T>(Form form, Func<T> work)
        {
            var filter = new InputFilter(form);
            Application.AddMessageFilter(filter);

            try
            {
                Task<T> task = Task.Run(work);

                while (!((IAsyncResult)task).AsyncWaitHandle.WaitOne(10))
                {
                    Application.DoEvents();
                }

                // Input that is still queued was typed or clicked while the form was busy.
                Application.DoEvents();
                return task.GetAwaiter().GetResult();
            }
            finally
            {
                Application.RemoveMessageFilter(filter);
            }
        }

        /// <summary>Runs a function on the control's UI thread and returns its result.</summary>
        public static T Invoke<T>(Control control, Func<T> function)
        {
            return control != null && control.InvokeRequired ? (T)control.Invoke(function) : function();
        }

        /// <summary>Discards mouse and keyboard input to one form, but not to dialogs it owns.</summary>
        sealed class InputFilter : IMessageFilter
        {
            readonly Form form;

            public InputFilter(Form form)
            {
                this.form = form;
            }

            public bool PreFilterMessage(ref Message m)
            {
                bool isInput = (m.Msg >= 0x00A0 && m.Msg <= 0x00AD) || // WM_NCMOUSEMOVE to WM_NCXBUTTONDBLCLK
                    (m.Msg >= 0x0100 && m.Msg <= 0x0109) || // WM_KEYFIRST to WM_KEYLAST
                    (m.Msg >= 0x0200 && m.Msg <= 0x020E); // WM_MOUSEFIRST to WM_MOUSELAST

                return isInput && Control.FromChildHandle(m.HWnd)?.FindForm() == form;
            }
        }
    }
}
