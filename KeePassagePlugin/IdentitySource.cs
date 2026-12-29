using AgeSharp;
using KeePass;
using KeePassLib.Serialization;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    /// <summary>Somewhere to get age identities from when opening a database: an identity file.</summary>
    sealed class IdentitySource : IEquatable<IdentitySource>
    {
        const string filePrefix = "file:";

        /// <summary>The file path.</summary>
        public string Value { get; }

        IdentitySource(string value)
        {
            Value = value;
        }

        public static IdentitySource FromFile(string path)
        {
            return new IdentitySource(path);
        }

        public IIdentity CreateIdentity(Form owner)
        {
            return new LazyIdentityFile(Value, owner);
        }

        public string Serialize()
        {
            return filePrefix + Value;
        }

        public static IdentitySource Deserialize(string text)
        {
            return text.StartsWith(filePrefix) && text.Length > filePrefix.Length
                ? FromFile(text.Substring(filePrefix.Length))
                : null;
        }

        public override string ToString()
        {
            return "Identity file: " + Value;
        }

        public bool Equals(IdentitySource other)
        {
            return other != null && string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as IdentitySource);
        }

        public override int GetHashCode()
        {
            return StringComparer.OrdinalIgnoreCase.GetHashCode(Value);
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
