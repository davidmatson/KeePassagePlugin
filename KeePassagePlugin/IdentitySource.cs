using AgeSharp;
using KeePass;
using KeePassLib.Cryptography;
using KeePassLib.Serialization;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    enum IdentitySourceKind
    {
        File,
        Plugin,
        Embedded,
    }

    /// <summary>
    /// Somewhere to get age identities from when opening a database: a file, a plugin by name, or the database's own
    /// header (see <see cref="EmbeddedIdentities"/>).
    /// </summary>
    sealed class IdentitySource : IEquatable<IdentitySource>
    {
        const string filePrefix = "file:";
        const string pluginPrefix = "plugin:";
        const string embeddedPrefix = "embedded:";

        readonly string embeddedKind;
        readonly string embeddedName;

        public IdentitySourceKind Kind { get; }

        /// <summary>The file path, the plugin name (the part after "age-plugin-"), or a hash of the content.</summary>
        public string Value { get; }

        /// <summary>What the database has, if that is where this is from. Null once deserialized.</summary>
        public string Content { get; }

        IdentitySource(IdentitySourceKind kind, string value)
        {
            Kind = kind;
            Value = value;
        }

        IdentitySource(string content, string kind, string name)
            : this(IdentitySourceKind.Embedded,
                  MemUtil.ByteArrayToHexString(CryptoUtil.HashSha256(Encoding.UTF8.GetBytes(content))))
        {
            Content = content;
            embeddedKind = kind;
            embeddedName = name;
        }

        public static IdentitySource FromFile(string path)
        {
            return new IdentitySource(IdentitySourceKind.File, path);
        }

        /// <exception cref="FormatException">The plugin name is invalid.</exception>
        public static IdentitySource FromPlugin(string name)
        {
            PluginIdentity.FromPluginName(name); // Validates the name.
            return new IdentitySource(IdentitySourceKind.Plugin, name);
        }

        /// <param name="content">What the database has.</param>
        /// <param name="kind">What the user is told that it is, such as "Identity file".</param>
        /// <param name="name">What comes after that, to tell it from others.</param>
        public static IdentitySource FromEmbedded(string content, string kind, string name)
        {
            return new IdentitySource(content, kind, name);
        }

        public IIdentity CreateIdentity(PluginCallbacks callbacks, Form owner)
        {
            switch (Kind)
            {
                case IdentitySourceKind.Plugin:
                    return PluginIdentity.FromPluginName(Value, callbacks);
                case IdentitySourceKind.Embedded:
                    return new LazyIdentityFile(embeddedName,
                        () => EmbeddedIdentities.Load(Content, embeddedName, callbacks, owner), callbacks, owner);
                default:
                    return new LazyIdentityFile(IdentityFiles.Quote(Value),
                        () => IdentityFiles.Load(Value, callbacks, owner), callbacks, owner);
            }
        }

        public string Serialize()
        {
            switch (Kind)
            {
                case IdentitySourceKind.Plugin:
                    return pluginPrefix + Value;
                case IdentitySourceKind.Embedded:
                    return embeddedPrefix + Value;
                default:
                    return filePrefix + Value;
            }
        }

        public static IdentitySource Deserialize(string text)
        {
            try
            {
                if (text.StartsWith(pluginPrefix))
                {
                    return FromPlugin(text.Substring(pluginPrefix.Length));
                }

                if (text.StartsWith(filePrefix) && text.Length > filePrefix.Length)
                {
                    return FromFile(text.Substring(filePrefix.Length));
                }

                if (text.StartsWith(embeddedPrefix))
                {
                    return new IdentitySource(IdentitySourceKind.Embedded, text.Substring(embeddedPrefix.Length));
                }
            }
            catch (FormatException)
            {
            }

            return null;
        }

        public override string ToString()
        {
            switch (Kind)
            {
                case IdentitySourceKind.Plugin:
                    return "Plugin: age-plugin-" + Value;
                case IdentitySourceKind.Embedded:
                    return embeddedKind + " " + embeddedName;
                default:
                    return "Identity file: " + Value;
            }
        }

        public bool Equals(IdentitySource other)
        {
            return other != null && Kind == other.Kind &&
                string.Equals(Value, other.Value, Kind == IdentitySourceKind.File
                    ? StringComparison.OrdinalIgnoreCase
                    : StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as IdentitySource);
        }

        public override int GetHashCode()
        {
            return Kind.GetHashCode() ^ StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
        }
    }

    /// <summary>
    /// Remembers which identity sources were used for each database, in the local KeePass configuration (never in
    /// the database), following KeePass's own "Remember key sources" option. Of those that are in the database itself,
    /// only a hash is remembered, for their place in the list.
    /// </summary>
    static class IdentitySourceStore
    {
        const string keyPrefix = "KeePassage.IdentitySources:";

        static string GetKey(IOConnectionInfo ioInfo)
        {
            return keyPrefix + ioInfo.Path;
        }

        /// <summary>
        /// Returns the sources to offer for a database: those remembered, in their order, and then those in the
        /// database that aren't among them, in the database's order.
        /// </summary>
        public static IReadOnlyList<IdentitySource> Load(IOConnectionInfo ioInfo,
            IReadOnlyList<IdentitySource> embedded)
        {
            return Load(ioInfo)
                .Select(source => source.Kind == IdentitySourceKind.Embedded
                    ? embedded.FirstOrDefault(source.Equals)
                    : source)
                .Where(source => source != null)
                .Union(embedded)
                .ToList();
        }

        static IReadOnlyList<IdentitySource> Load(IOConnectionInfo ioInfo)
        {
            if (ioInfo == null || string.IsNullOrEmpty(ioInfo.Path))
            {
                return new IdentitySource[0];
            }

            string value = Program.Config.CustomConfig.GetString(GetKey(ioInfo), string.Empty);
            return value.Split('\n')
                .Select(line => IdentitySource.Deserialize(line.TrimEnd('\r')))
                .Where(source => source != null)
                .ToList();
        }

        public static void Save(IOConnectionInfo ioInfo, IEnumerable<IdentitySource> sources)
        {
            if (ioInfo == null || string.IsNullOrEmpty(ioInfo.Path) || !Program.Config.Defaults.RememberKeySources)
            {
                return;
            }

            string value = string.Join("\n", sources.Select(source => source.Serialize()));
            Program.Config.CustomConfig.SetString(GetKey(ioInfo), value.Length == 0 ? null : value);
        }
    }
}
