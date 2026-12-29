using System.Text;

namespace KeePassagePlugin
{
    static class AgeHeaderInspector
    {
        /// <summary>
        /// Returns whether a binary age file was encrypted with a passphrase (an scrypt stanza) rather than to
        /// recipients. The age header is plain text: a version line, one "-> TYPE ARGS" line per stanza (each
        /// followed by its body lines), and a final "--- MAC" line.
        /// </summary>
        public static bool IsPassphraseProtected(byte[] ageFile)
        {
            if (ageFile == null)
            {
                return false;
            }

            // Only ASCII is meaningful in the header; Latin-1 maps each byte to one char so nothing is lost.
            string text = Encoding.GetEncoding(28591).GetString(ageFile);

            foreach (string line in text.Split('\n'))
            {
                if (line.StartsWith("---"))
                {
                    break;
                }

                if (line.StartsWith("-> scrypt "))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
