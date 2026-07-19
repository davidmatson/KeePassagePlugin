using Age;
using Age.Recipients;
using System.IO;
using System.Security.Cryptography;

namespace KeePassagePlugin
{
    class KeyCreationFormResultProvider : IKeyCreationFormResultProvider
    {
        public KeyCreationFormResult Create(params IRecipient[] recipients)
        {
            byte[] masterKey = CreateKey();
            byte[] encryptedMasterKey = Encrypt(masterKey, recipients);
            return new KeyCreationFormResult { MasterKey = masterKey, EncryptedMasterKey = encryptedMasterKey };
        }

        static byte[] CreateKey()
        {
            using (var generator = RandomNumberGenerator.Create())
            {
                byte[] result = new byte[32];
                generator.GetBytes(result);
                return result;
            }
        }

        static byte[] Encrypt(byte[] plaintext, params IRecipient[] recipients)
        {
            using (MemoryStream inputStream = MemoryStreamFactory.Create(plaintext))
            using (MemoryStream outputStream = new MemoryStream())
            {
                AgeEncrypt.Encrypt(inputStream, outputStream, recipients);
                outputStream.Flush();
                outputStream.Position = 0;
                return outputStream.ReadBytesToEnd();
            }
        }
    }
}
