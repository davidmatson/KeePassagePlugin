using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace FakePlugin
{
    /// <summary>
    /// An age plugin for tests. It doesn't encrypt: it "wraps" a file key by putting it in a "kptest" stanza as it is.
    /// The environment variable KPTEST_MODE says how it behaves before it answers:
    /// <list type="bullet">
    /// <item>(none): it just answers.</item>
    /// <item>error: it reports an error.</item>
    /// <item>secret, public: it asks for a PIN, hidden or not, and reports an error if it gets none. With -quiet after
    /// it, it ends without an error instead, and with -again, it asks twice.</item>
    /// <item>secret-fail: it asks for a PIN, and then reports that it can't decrypt. It does encrypt.</item>
    /// <item>secret-short: it asks for a PIN, and calls it too short and asks again. With -fail after it, it then
    /// reports that it can't decrypt.</item>
    /// <item>secret-hang: it asks for a PIN and then hangs.</item>
    /// <item>confirm: it asks for a YubiKey to be inserted, as age-plugin-yubikey does, and gives up on No.</item>
    /// <item>slow: it takes longer than the five seconds after which the user is told that it is waiting.</item>
    /// <item>hang, noread: it hangs, after reading its input or without doing so.</item>
    /// <item>msg-slow, msg-hang: the same as slow and hang, after showing a message.</item>
    /// </list>
    /// It writes what happens to the file that KPTEST_LOG names.
    /// </summary>
    static class Program
    {
        const string stanzaType = "kptest";
        static readonly TimeSpan slowTime = TimeSpan.FromSeconds(6.5);

        static readonly TextReader input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        static readonly TextWriter output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));

        static int Main(string[] args)
        {
            string phase = args.FirstOrDefault() ?? string.Empty;
            string mode = Environment.GetEnvironmentVariable("KPTEST_MODE") ?? string.Empty;
            Log("started " + Process.GetCurrentProcess().Id);

            if (mode == "noread")
            {
                Hang();
            }

            var fileKeys = new List<byte[]>();
            var stanzas = new List<Stanza>();

            for (Stanza stanza = Read(); stanza.Type != "done"; stanza = Read())
            {
                if (stanza.Type == "wrap-file-key")
                {
                    fileKeys.Add(stanza.Body);
                }
                else if (stanza.Type == "recipient-stanza")
                {
                    stanzas.Add(stanza);
                }
            }

            bool isDecrypting = phase == "--age-plugin=identity-v1";

            if (Behave(mode, isDecrypting ? "identity" : "recipient"))
            {
                if (isDecrypting)
                {
                    Unwrap(stanzas);
                }
                else
                {
                    Wrap(fileKeys);
                }
            }

            Write("done");
            return 0;
        }

        static void Wrap(List<byte[]> fileKeys)
        {
            for (int i = 0; i < fileKeys.Count; i++)
            {
                Write("recipient-stanza", new[] { i.ToString(), stanzaType }, fileKeys[i]);
                Read();
            }
        }

        static void Unwrap(List<Stanza> stanzas)
        {
            foreach (Stanza stanza in stanzas.Where(s => s.Arguments.ElementAtOrDefault(1) == stanzaType))
            {
                Write("file-key", new[] { stanza.Arguments[0] }, stanza.Body);
                Read();
            }
        }

        /// <summary>Does what the mode says. Returns whether to answer then.</summary>
        static bool Behave(string mode, string errorKind)
        {
            switch (mode)
            {
                case "error":
                    ReportError(errorKind, "no token inserted", "0");
                    return false;
                case "confirm":
                    return Confirm("Please insert YubiKey", "YubiKey is plugged in", "Skip this YubiKey");
                case "slow":
                    Thread.Sleep(slowTime);
                    return true;
                case "hang":
                    Hang();
                    return false;
                case "msg-slow":
                    ShowMessage();
                    Thread.Sleep(slowTime);
                    return true;
                case "msg-hang":
                    ShowMessage();
                    Hang();
                    return false;
            }

            bool isForDecrypting = mode.EndsWith("-fail");

            if (!mode.StartsWith("secret") && !mode.StartsWith("public") || isForDecrypting && errorKind != "identity")
            {
                return true;
            }

            string request = mode.StartsWith("secret") ? "request-secret" : "request-public";
            bool hasPin = AskForPin(request) || mode.EndsWith("-again") && AskForPin(request);

            if (hasPin && mode.StartsWith("secret-short"))
            {
                hasPin = AskForPin(request, "PIN was too short. Enter PIN");
            }

            if (!hasPin && !mode.EndsWith("-quiet"))
            {
                ReportError(errorKind, "PIN required", "0");
            }

            if (hasPin && isForDecrypting)
            {
                ReportError("stanza", "can't decrypt", "0", "0");
                return false;
            }

            if (hasPin && mode == "secret-hang")
            {
                Hang();
            }

            return hasPin;
        }

        static bool AskForPin(string request, string prompt = "Enter PIN")
        {
            Write(request, body: Encoding.UTF8.GetBytes(prompt));
            Stanza answer = Read();
            Log("answer " + answer.Type + " " + Encoding.UTF8.GetString(answer.Body));
            return answer.Type == "ok";
        }

        static bool Confirm(string message, string yes, string no)
        {
            Write("confirm", new[] { ToBase64(Encoding.UTF8.GetBytes(yes)), ToBase64(Encoding.UTF8.GetBytes(no)) },
                Encoding.UTF8.GetBytes(message));
            Stanza answer = Read();
            Log("answer " + answer.Type + " " + string.Join(" ", answer.Arguments));
            return answer.Arguments.FirstOrDefault() == "yes";
        }

        static void ShowMessage()
        {
            Write("msg", body: Encoding.UTF8.GetBytes("please touch your token"));
            Read();
        }

        static void ReportError(string kind, string message, params string[] indexes)
        {
            Write("error", new[] { kind }.Concat(indexes).ToArray(), Encoding.UTF8.GetBytes(message));
            Read();
        }

        static void Hang()
        {
            Thread.Sleep(Timeout.Infinite);
        }

        static void Log(string text)
        {
            string path = Environment.GetEnvironmentVariable("KPTEST_LOG");

            if (path != null)
            {
                File.AppendAllText(path, text + Environment.NewLine);
            }
        }

        // The body of a stanza is base64 in lines of 64 characters. One that is shorter, or empty, ends it.
        const int bodyLineLength = 64;

        static Stanza Read()
        {
            string[] parts = (input.ReadLine() ?? throw new EndOfStreamException()).Split(' ');
            StringBuilder body = new StringBuilder();
            string line;

            do
            {
                line = input.ReadLine() ?? throw new EndOfStreamException();
                body.Append(line);
            }
            while (line.Length == bodyLineLength);

            int padding = (4 - body.Length % 4) % 4;
            return new Stanza
            {
                Type = parts[1],
                Arguments = parts.Skip(2).ToArray(),
                Body = Convert.FromBase64String(body + new string('=', padding)),
            };
        }

        static void Write(string type, string[] arguments = null, byte[] body = null)
        {
            string text = ToBase64(body ?? new byte[0]);
            output.Write("-> " + string.Join(" ", new[] { type }.Concat(arguments ?? new string[0])) + "\n");

            for (int i = 0; i <= text.Length; i += bodyLineLength)
            {
                output.Write(text.Substring(i, Math.Min(bodyLineLength, text.Length - i)) + "\n");
            }

            output.Flush();
        }

        static string ToBase64(byte[] data)
        {
            return Convert.ToBase64String(data).TrimEnd('=');
        }

        sealed class Stanza
        {
            public string Type;
            public string[] Arguments;
            public byte[] Body;
        }
    }
}
