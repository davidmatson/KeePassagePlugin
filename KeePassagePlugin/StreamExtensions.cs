using System;
using System.IO;

namespace KeePassagePlugin
{
    static class StreamExtensions
    {
        public static byte[] ReadBytesToEnd(this Stream stream)
        {
            long possibleToRead = stream.Length - stream.Position;

            if (possibleToRead > int.MaxValue)
            {
                throw new InvalidOperationException("Stream is too large to read.");
            }

            int totalToRead = (int)possibleToRead;
            byte[] result = new byte[totalToRead];
            int currentRead;
            int totalRead = 0;

            do
            {
                currentRead = stream.Read(result, totalRead, totalToRead - totalRead);
                totalRead += currentRead;
            }
            while (currentRead != 0 && totalRead != totalToRead);

            if (totalRead != totalToRead)
            {
                throw new InvalidOperationException("Failed to read to the end of the stream.");
            }

            return result;
        }

    }
}
