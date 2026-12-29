using AgeSharp;
using KeePassagePlugin.Forms;
using KeePassLib.Utility;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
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
        /// <param name="owner">The window to show prompts over.</param>
        /// <exception cref="OperationCanceledException">The user cancelled the passphrase prompt.</exception>
        public static IReadOnlyList<IIdentity> Load(string path, Form owner)
        {
            byte[] bytes = File.ReadAllBytes(path);
            string text = Encoding.UTF8.GetString(bytes);
            string trimmed = text.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');

            if (trimmed.StartsWith("age-encryption.org/v1") ||
                trimmed.StartsWith("-----BEGIN AGE ENCRYPTED FILE-----"))
            {
                return LoadEncrypted(path, bytes, owner);
            }

            if (trimmed.StartsWith("-----BEGIN"))
            {
                return new[] { SshIdentity.Parse(text, () => AskForPassphrase("SSH key", path, owner)) };
            }

            return Identities.Parse(text);
        }

        static IReadOnlyList<IIdentity> LoadEncrypted(string path, byte[] bytes, Form owner)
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
                    ShowIncorrectPassphrase("identity file", path);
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
                    return Identities.Parse(Encoding.UTF8.GetString(plaintext));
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
            string passphrase = TextInputForm.Ask(owner, title, $"Enter the passphrase for the {kind} \"{path}\":",
                multiline: false, secret: true);
            return passphrase?.ToCharArray() ?? throw new OperationCanceledException();
        }

        public static void ShowIncorrectPassphrase(string kind, string path)
        {
            MessageService.ShowWarning($"The passphrase for the {kind} \"{path}\" is incorrect.");
        }

        /// <summary>Returns the public recipient for an identity.</summary>
        public static IRecipient GetRecipient(IIdentity identity)
        {
            return ((IIdentityWithRecipient)identity).Recipient;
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
    /// Wraps one identity source so that a failure (such as a missing file) is recorded and decryption moves on to
    /// the next source, rather than stopping. Cancelling a prompt still stops everything.
    /// </summary>
    sealed class FailureTolerantIdentity : IIdentity
    {
        readonly IIdentity inner;
        readonly string description;
        readonly IList<string> errors;

        public FailureTolerantIdentity(IIdentity inner, string description, IList<string> errors)
        {
            this.inner = inner;
            this.description = description;
            this.errors = errors;
        }

        public bool TryUnwrap(Stanza stanza, Span<byte> fileKey)
        {
            return TryUnwrap(new[] { stanza }, fileKey);
        }

        public bool TryUnwrap(IReadOnlyList<Stanza> stanzas, Span<byte> fileKey)
        {
            try
            {
                return inner.TryUnwrap(stanzas, fileKey);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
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
        readonly Form owner;
        IReadOnlyList<IIdentity> identities;

        public LazyIdentityFile(string path, Form owner)
        {
            this.path = path;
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
                identities = IdentityFiles.Load(path, owner);
            }

            foreach (IIdentity identity in identities)
            {
                if (TryUnwrap(identity, stanzas, fileKey))
                {
                    return true;
                }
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
                    IdentityFiles.ShowIncorrectPassphrase("SSH key", path);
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
