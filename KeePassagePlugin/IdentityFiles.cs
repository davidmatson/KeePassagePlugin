using AgeSharp;
using KeePassagePlugin.Forms;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace KeePassagePlugin
{
    static class IdentityFiles
    {
        /// <summary>
        /// Loads the identities in an age identity file, a passphrase-protected age identity file, or an SSH
        /// private key. The caller disposes them. A protected age identity file's passphrase is asked for here; a
        /// protected SSH key's only once the identity is used on something encrypted to that key.
        /// </summary>
        /// <param name="path">The file.</param>
        /// <param name="callbacks">For the plugins of the file's identities.</param>
        /// <param name="owner">The window to show prompts over.</param>
        /// <param name="textRead">Given the text of an age identity file, decrypted if it was protected.</param>
        /// <exception cref="OperationCanceledException">The user cancelled the passphrase prompt.</exception>
        public static IReadOnlyList<IIdentity> Load(string path, IPluginCallbacks callbacks, Form owner,
            Action<string> textRead = null)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text = Encoding.UTF8.GetString(bytes);
            string trimmed = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');

            if (trimmed.StartsWith("age-encryption.org/v1") ||
                trimmed.StartsWith("-----BEGIN AGE ENCRYPTED FILE-----"))
            {
                return LoadEncrypted(path, bytes, callbacks, owner, textRead);
            }

            if (trimmed.StartsWith("-----BEGIN"))
            {
                return new[] { SshIdentity.Parse(text, () => AskForPassphrase("SSH key", path, owner)) };
            }

            textRead?.Invoke(text);
            return Identities.Parse(CommentOutRecipients(text), callbacks);
        }

        /// <summary>
        /// Turns lines that are recipients into comments, in a file with a plugin's identity. People who put the
        /// recipient there themselves leave out the "# Recipient:" that a plugin writes before it.
        /// </summary>
        static string CommentOutRecipients(string text)
        {
            return Regex.IsMatch(text, "^AGE-PLUGIN-", RegexOptions.Multiline)
                ? Regex.Replace(text, @"^(?=[ \t]*age1)", "# ", RegexOptions.Multiline)
                : text;
        }

        // This doesn't use the library's EncryptedIdentityFile, which shows its identities one stanza at a time.
        // That would run a plugin in the file once for each of the database's recipients, and try the identities
        // in the order of those recipients rather than the file's.
        static IReadOnlyList<IIdentity> LoadEncrypted(string path, byte[] bytes, IPluginCallbacks callbacks,
            Form owner, Action<string> textRead)
        {
            while (true)
            {
                char[] characters = AskForPassphrase("identity file", path, owner);
                byte[] plaintext;

                try
                {
                    using (Passphrase passphrase = new Passphrase(characters))
                    {
                        plaintext = new Identities(passphrase).Decrypt(bytes);
                    }
                }
                catch (NoIdentityMatchException exception) when (exception.IsIncorrectPassphrase)
                {
                    ShowIncorrectPassphrase("identity file", path, owner);
                    continue;
                }
                catch (NoIdentityMatchException)
                {
                    throw new FormatException("The identity file is encrypted, but not with a passphrase.");
                }
                finally
                {
                    Array.Clear(characters, 0, characters.Length);
                }

                try
                {
                    string text = Encoding.UTF8.GetString(plaintext);
                    textRead?.Invoke(text);
                    return Identities.Parse(text, callbacks);
                }
                finally
                {
                    MemUtil.ZeroByteArray(plaintext);
                }
            }
        }

        /// <exception cref="OperationCanceledException">The user cancelled the prompt.</exception>
        static char[] AskForPassphrase(string kind, string path, Form owner)
        {
            string title = char.ToUpperInvariant(kind[0]) + kind.Substring(1) + " passphrase";
            string passphrase = UiThread.Invoke(owner, () => TextInputForm.Ask(owner, title,
                $"Enter the passphrase for the {kind} \"{path}\":", multiline: false, secret: true));

            return passphrase?.ToCharArray() ?? throw new OperationCanceledException();
        }

        public static void ShowIncorrectPassphrase(string kind, string path, Form owner)
        {
            UiThread.Invoke(owner, () =>
            {
                MessageService.ShowWarning($"The passphrase for the {kind} \"{path}\" is incorrect.");
                return true;
            });
        }

        /// <summary>
        /// Returns the recipients on lines of their own, or in "# Recipient: age1..." comments, which plugins such as
        /// age-plugin-yubikey write above each identity, since a plugin's recipient can't be derived from its
        /// identity.
        /// </summary>
        public static IReadOnlyList<string> FindRecipients(string text)
        {
            return text.Split('\n')
                .Select(line => Regex.Match(line, @"^(?:#\s*Recipient:)?\s*(age1\S+)\s*$"))
                .Where(match => match.Success)
                .Select(match => match.Groups[1].Value)
                .ToList();
        }

        /// <summary>Returns the public recipient for an identity, or null if it can't be derived (plugins).</summary>
        public static IRecipient GetRecipient(IIdentity identity)
        {
            // A plugin identity's Recipient hands the plugin the identity itself, which not every plugin
            // supports, and its description doesn't say which key it is.
            return identity is PluginIdentity ? null : (identity as IIdentityWithRecipient)?.Recipient;
        }

        /// <summary>A short, user-facing description of a recipient.</summary>
        public static string Describe(IRecipient recipient)
        {
            switch (recipient)
            {
                case SshEd25519Recipient _:
                    return "SSH Ed25519 public key";
                case SshRsaRecipient _:
                    return "SSH RSA public key";
                default:
                    return recipient.ToString();
            }
        }
    }

    /// <summary>
    /// Wraps one identity source so that a failure (a missing file, a plugin that isn't installed or rejects its
    /// identity) is recorded and decryption moves on to the next source, rather than stopping. Cancelling a
    /// prompt, including a plugin's, still stops everything.
    /// </summary>
    sealed class FailureTolerantIdentity : IIdentity
    {
        readonly IIdentity inner;
        readonly string description;
        readonly IList<string> errors;
        readonly PluginCallbacks callbacks;

        public FailureTolerantIdentity(IIdentity inner, string description, IList<string> errors,
            PluginCallbacks callbacks)
        {
            this.inner = inner;
            this.description = description;
            this.errors = errors;
            this.callbacks = callbacks;
        }

        public bool TryUnwrap(Stanza stanza, Span<byte> fileKey)
        {
            return TryUnwrap(new[] { stanza }, fileKey);
        }

        public bool TryUnwrap(IReadOnlyList<Stanza> stanzas, Span<byte> fileKey)
        {
            try
            {
                bool unwrapped = inner.TryUnwrap(stanzas, fileKey);
                callbacks?.ThrowIfCancelled();
                return unwrapped;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                callbacks?.ThrowIfCancelled();
                errors.Add(description + ": " + exception.Message);
                return false;
            }
        }

        public void Dispose()
        {
            inner.Dispose();
        }
    }

    /// <summary>
    /// An identity file that is only read (and its passphrase only asked for) when decryption gets to it, so
    /// earlier identities in the list can succeed without prompting for later ones.
    /// </summary>
    sealed class LazyIdentityFile : IIdentity
    {
        readonly string path;
        readonly PluginCallbacks callbacks;
        readonly Form owner;
        IReadOnlyList<IIdentity> identities;

        public LazyIdentityFile(string path, PluginCallbacks callbacks, Form owner)
        {
            this.path = path;
            this.callbacks = callbacks;
            this.owner = owner;
        }

        public bool TryUnwrap(Stanza stanza, Span<byte> fileKey)
        {
            return TryUnwrap(new[] { stanza }, fileKey);
        }

        public bool TryUnwrap(IReadOnlyList<Stanza> stanzas, Span<byte> fileKey)
        {
            if (identities == null)
            {
                identities = IdentityFiles.Load(path, callbacks, owner);
            }

            foreach (IIdentity identity in identities)
            {
                if (TryUnwrap(identity, stanzas, fileKey))
                {
                    return true;
                }

                callbacks?.ThrowIfCancelled();
            }

            return false;
        }

        bool TryUnwrap(IIdentity identity, IReadOnlyList<Stanza> stanzas, Span<byte> fileKey)
        {
            while (true)
            {
                try
                {
                    return identity.TryUnwrap(stanzas, fileKey);
                }
                catch (AgeIncorrectPassphraseException)
                {
                    // A protected SSH key, which asks for its passphrase again when it is tried again.
                    IdentityFiles.ShowIncorrectPassphrase("SSH key", path, owner);
                }
            }
        }

        public void Dispose()
        {
            if (identities == null)
            {
                return;
            }

            foreach (IIdentity identity in identities)
            {
                identity.Dispose();
            }
        }
    }
}
