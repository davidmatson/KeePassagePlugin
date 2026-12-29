using AgeSharp;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    /// <summary>
    /// Identities stored in a database's header, in the order to try them. Anyone who has the file can read them, and
    /// they are used before KeePass can tell whether the file was tampered with. So only two kinds are stored, and
    /// nothing else that a file may have there is used: age identity files protected with a passphrase, and identities
    /// of plugins that are known to keep no secrets in them.
    /// </summary>
    /// <remarks>
    /// The field is text: entries separated by an empty line, each either an armored age file or identity lines.
    /// </remarks>
    static class EmbeddedIdentities
    {
        /// <summary>
        /// The plugins that a database may start. Before adding one, check that its identities are not secret, and that
        /// it is safe to give it an identity and stanzas made by an attacker.
        /// </summary>
        static readonly string[] allowedPlugins = { "yubikey" };

        const string whereStored = "stored in this database";

        /// <summary>Reads a database's identities. They are only checked when they are used.</summary>
        /// <param name="field">The field's value, or null.</param>
        public static IReadOnlyList<IdentitySource> Parse(byte[] field)
        {
            List<string> entries = Encoding.UTF8.GetString(field ?? new byte[0])
                .Replace("\r", string.Empty)
                .Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(entry => entry.Trim('\n'))
                .Where(entry => entry.Length > 0)
                .Distinct()
                .ToList();
            List<string> kinds = entries.Select(DescribeKind).ToList();

            return entries.Select((entry, i) =>
            {
                int number = kinds.Take(i + 1).Count(kind => kind == kinds[i]);
                bool isOnlyOne = kinds.Count(kind => kind == kinds[i]) == 1;
                return IdentitySource.FromEmbedded(entry, kinds[i],
                    isOnlyOne ? whereStored : number + " " + whereStored);
            }).ToList();
        }

        /// <summary>Returns the field's value for the sources to be stored, or null if there are none.</summary>
        public static byte[] Format(IEnumerable<IdentitySource> sources)
        {
            List<string> entries = sources
                .Where(source => source.Kind == IdentitySourceKind.Embedded)
                .Select(source => source.Content)
                .ToList();

            return entries.Count == 0 ? null : Encoding.UTF8.GetBytes(string.Join("\n\n", entries) + "\n");
        }

        /// <summary>
        /// Returns the source that an identity file becomes when it is stored in a database, or null and why it can't
        /// be.
        /// </summary>
        /// <param name="file">The file's contents.</param>
        /// <param name="identities">The identities in it.</param>
        /// <param name="problem">Why it can't be stored.</param>
        public static IdentitySource FromFile(byte[] file, IReadOnlyList<IIdentity> identities, out string problem)
        {
            bool isProtected = IdentityFiles.IsEncrypted(file);
            problem = null;

            if (!isProtected && identities.Any(identity => !(identity is PluginIdentity)))
            {
                problem = "Only age identity files that are protected with a passphrase (age -p) can be stored in " +
                    "the database, because anyone who has the database file can read them. SSH keys can't be, even " +
                    "with a passphrase.";
                return null;
            }

            if (!AreAllowed(identities, isProtected))
            {
                problem = "This file has an identity of a plugin that can't be stored in a database. These can be: " +
                    string.Join(", ", allowedPlugins.Select(name => "age-plugin-" + name)) + ".";
                return null;
            }

            // Without a plugin identity file's comments, which can say more about the key than its identity does.
            string content = isProtected
                ? Armored(file)
                : string.Join("\n", identities.Cast<PluginIdentity>().Select(identity => identity.ToSecretString()));

            return IdentitySource.FromEmbedded(content, DescribeKind(content), whereStored);
        }

        /// <summary>Loads the identities in an entry. The caller disposes them.</summary>
        /// <param name="content">The entry.</param>
        /// <param name="name">How prompts tell it from others, after saying that it is an identity file.</param>
        /// <param name="callbacks">For the plugins of its identities.</param>
        /// <param name="owner">The window to show prompts over.</param>
        /// <exception cref="FormatException">It isn't one that a database may have.</exception>
        /// <exception cref="OperationCanceledException">The user cancelled the passphrase prompt.</exception>
        public static IReadOnlyList<IIdentity> Load(string content, string name, IPluginCallbacks callbacks,
            Form owner)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(content);
            bool isProtected = IdentityFiles.IsEncrypted(bytes);

            if (isProtected && !AgeHeaderInspector.IsPassphraseProtected(Binary(bytes)))
            {
                throw new FormatException("It isn't protected with a passphrase.");
            }

            // Not IdentityFiles.Load, which also reads SSH keys.
            IReadOnlyList<IIdentity> identities = isProtected
                ? IdentityFiles.LoadEncrypted(bytes, name, callbacks, owner)
                : Identities.Parse(content, callbacks);

            if (!AreAllowed(identities, isProtected))
            {
                foreach (IIdentity identity in identities)
                {
                    identity.Dispose();
                }

                throw new FormatException("It isn't of a kind that may be used from a database. If you trust it, use " +
                    "an identity file instead.");
            }

            return identities;
        }

        static bool AreAllowed(IEnumerable<IIdentity> identities, bool isProtected)
        {
            return identities.All(identity => identity is PluginIdentity plugin
                ? allowedPlugins.Any(name => IsOfPlugin(plugin.ToSecretString(), name))
                : isProtected);
        }

        /// <summary>Returns whether an identity's text (AGE-PLUGIN-NAME-1...) is of a plugin.</summary>
        static bool IsOfPlugin(string identity, string plugin)
        {
            // The last 1 is what separates the name from the data, which has none.
            return identity.Substring(0, identity.LastIndexOf('1') + 1) ==
                "AGE-PLUGIN-" + plugin.ToUpperInvariant() + "-1";
        }

        static string DescribeKind(string content)
        {
            return IdentityFiles.IsEncrypted(Encoding.UTF8.GetBytes(content)) ? "Identity file"
                : content.Split('\n').All(line => IsOfPlugin(line, "yubikey")) ? "YubiKey identity"
                : "Identity";
        }

        static string Armored(byte[] file)
        {
            using (MemoryStream input = MemoryStreamFactory.Create(Binary(file)))
            using (MemoryStream output = new MemoryStream())
            {
                Armor.Encode(input, output);
                return Encoding.ASCII.GetString(output.ToArray()).Replace("\r", string.Empty).Trim('\n');
            }
        }

        static byte[] Binary(byte[] file)
        {
            if (!IdentityFiles.IsArmored(file))
            {
                return file;
            }

            using (MemoryStream input = MemoryStreamFactory.Create(file))
            using (MemoryStream output = new MemoryStream())
            {
                Armor.Decode(input, output);
                return output.ToArray();
            }
        }
    }
}
