using System.IO;

namespace KeePassagePlugin
{
    static class MemoryStreamFactory
    {
        public static MemoryStream Create(byte[] data)
        {
            MemoryStream stream = new MemoryStream();
            stream.Write(data, 0, data.Length);
            stream.Flush();
            stream.Position = 0;
            return stream;
        }
    }
}
