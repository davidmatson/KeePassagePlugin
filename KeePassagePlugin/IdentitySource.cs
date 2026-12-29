using AgeSharp;
using KeePass;
using KeePassLib.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    enum IdentitySourceKind
    {
        File,
        Plugin,
    }

    /// <summary>Somewhere to get age identities from when opening a database: a file, or a plugin by name.</summary>
    sealed class IdentitySource : IEquatable<IdentitySource>
    {
        const string filePrefix = "file:";
        const string pluginPrefix = "plugin:";

        public IdentitySourceKind Kind { get; }

        /// <summary>The file path, or the plugin name (the part after "age-plugin-").</summary>
        public string Value { get; }

        IdentitySource(IdentitySourceKind kind, string value)
        {
            Kind = kind;
            Value = value;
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

        public IIdentity CreateIdentity(PluginCallbacks callbacks, Form owner)
        {
            return Kind == IdentitySourceKind.Plugin
                ? (IIdentity)PluginIdentity.FromPluginName(Value, callbacks)
                : new LazyIdentityFile(Value, callbacks, owner);
        }

        public string Serialize()
        {
            return (Kind == IdentitySourceKind.Plugin ? pluginPrefix : filePrefix) + Value;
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
            }
            catch (FormatException)
            {
            }

            return null;
        }

        public override string ToString()
        {
            return Kind == IdentitySourceKind.Plugin
                ? "Plugin: age-plugin-" + Value
                : "Identity file: " + Value;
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
    /// the database), following KeePass's own "Remember key sources" option.
    /// </summary>
    static class IdentitySourceStore
    {
        const string keyPrefix = "KeePassage.IdentitySources:";

        static string GetKey(IOConnectionInfo ioInfo)
        {
            return keyPrefix + ioInfo.Path;
        }

        public static IReadOnlyList<IdentitySource> Load(IOConnectionInfo ioInfo)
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
