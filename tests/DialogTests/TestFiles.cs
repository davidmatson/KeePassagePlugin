using AgeSharp;
using KeePassagePlugin;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

namespace DialogTests
{
    /// <summary>The keys that tests use, made when they are first asked for.</summary>
    static class TestFiles
    {
        /// <summary>The passphrase of the protected identity files.</summary>
        public const string FilePassphrase = "file-pass";

        /// <summary>The passphrase of the protected SSH keys.</summary>
        public const string SshPassphrase = "secret-pass";

        // As little work as scrypt can be asked for within reason, as nothing here has to be safe.
        const int workFactor = 10;

        static readonly Dictionary<string, Action<string>> makers = new Dictionary<string, Action<string>>
        {
            ["x.txt"] = path => WriteIdentity(path, X25519Identity.Generate().ToSecretString()),
            ["other.txt"] = path => WriteIdentity(path, X25519Identity.Generate().ToSecretString()),
            ["pq.txt"] = path => WriteIdentity(path, MlKem768X25519Identity.Generate().ToSecretString()),
            ["empty.txt"] = path => File.WriteAllText(path, "# nothing\n"),
            ["ssh"] = path => MakeSshKey(path, "ed25519", string.Empty),
            ["rsa"] = path => MakeSshKey(path, "rsa", string.Empty),
            ["protected-ssh"] = path => MakeSshKey(path, "ed25519", SshPassphrase),
            ["protected-rsa"] = path => MakeSshKey(path, "rsa", SshPassphrase),
            ["x-protected.txt"] = path => File.WriteAllBytes(path, Protect(Read("x.txt"))),
            ["x-protected-armored.txt"] = path => File.WriteAllText(path, Armor(Protect(Read("x.txt")))),
            ["x-to-recipient.txt"] = path => File.WriteAllBytes(path, EncryptTo("x.txt", Read("x.txt"))),
        };

        public static string Folder { get; set; }

        public static string PluginLogPath => Path.Combine(Folder, "plugin.log");

        /// <summary>Returns the full path of a test file, made if it is one of those above.</summary>
        public static string PathOf(string name)
        {
            string path = Path.Combine(Folder, name);

            if (!File.Exists(path) && makers.TryGetValue(name, out Action<string> make))
            {
                make(path);
            }

            return path;
        }

        public static string Read(string name)
        {
            return File.ReadAllText(PathOf(name));
        }

        /// <summary>Returns the recipient, as text, of a file with one identity.</summary>
        public static string RecipientOf(string name)
        {
            string path = PathOf(name);

            if (File.Exists(path + ".pub"))
            {
                return File.ReadAllText(path + ".pub").Trim();
            }

            using (Identities identities = Identities.Parse(Read(name)))
            {
                return ((IIdentityWithRecipient)identities.Single()).Recipient.ToString();
            }
        }

        /// <summary>Returns the identity that names a plugin and says nothing else.</summary>
        public static string PluginIdentityText(string plugin)
        {
            return PluginIdentity.FromPluginName(plugin).ToSecretString();
        }

        /// <summary>A recipient that is encrypted to with <see cref="FakePlugin"/>, which its identity opens.</summary>
        public const string KpTestRecipient = "age1kptest1ppppppppe0002e";

        /// <summary>The same, of the YubiKey plugin that it stands in for.</summary>
        public const string YubiKeyRecipient = "age1yubikey1ppppppppt09a60";

        /// <summary>Encrypts text as age -p does.</summary>
        public static byte[] Protect(string text, string passphrase = FilePassphrase)
        {
            using (Passphrase recipient = new Passphrase(passphrase, workFactor))
            {
                return new Recipients(recipient).Encrypt(Encoding.UTF8.GetBytes(text));
            }
        }

        public static byte[] EncryptTo(string identityFile, string text)
        {
            return new Recipients(Recipients.ParseOne(RecipientOf(identityFile))).Encrypt(Encoding.UTF8.GetBytes(text));
        }

        public static string Armor(byte[] ageFile)
        {
            using (MemoryStream output = new MemoryStream())
            {
                AgeSharp.Armor.Encode(new MemoryStream(ageFile), output);
                return Encoding.ASCII.GetString(output.ToArray()).Trim();
            }
        }

        /// <summary>
        /// Makes a master key encrypted to the identities in test files. The name "kptest" is for that plugin.
        /// </summary>
        public static KeyCreationFormResult NewKey(params string[] identityFiles)
        {
            return new KeyCreationFormResultProvider().Create(identityFiles
                .Select(name => name == "kptest"
                    ? PluginIdentity.FromPluginName(name).Recipient
                    : Recipients.ParseOne(RecipientOf(name)))
                .ToArray());
        }

        static void WriteIdentity(string path, string identity)
        {
            File.WriteAllText(path, "# made for a test\n" + identity + "\n");
        }

        static void MakeSshKey(string path, string type, string passphrase)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo("ssh-keygen",
                $"-q -t {type} -N \"{passphrase}\" -C test -f \"{path}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using (Process process = Process.Start(startInfo))
            {
                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException("ssh-keygen failed.");
                }
            }
        }
    }
}
