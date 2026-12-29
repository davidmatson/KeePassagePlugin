using AgeSharp;
using System.IO;

namespace KeePassagePlugin
{
    class KeyPromptFormResultProvider : IKeyPromptFormResultProvider
    {
        readonly byte[] encryptedMasterKey;

        public KeyPromptFormResultProvider(byte[] encryptedMasterKey)
        {
            this.encryptedMasterKey = encryptedMasterKey;
        }

        public KeyPromptFormResult Create(params IIdentity[] identities)
        {
            byte[] masterKey = Decrypt(encryptedMasterKey, identities);
            return new KeyPromptFormResult { MasterKey = masterKey };
        }

        static byte[] Decrypt(byte[] ciphertext, params IIdentity[] identities)
        {
            using (MemoryStream inputStream = MemoryStreamFactory.Create(ciphertext))
            using (MemoryStream outputStream = new MemoryStream())
            {
                new Identities(identities).Decrypt(inputStream, outputStream);
                outputStream.Flush();
                outputStream.Position = 0;
                return outputStream.ReadBytesToEnd();
            }
        }
    }
}
