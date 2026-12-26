using System;

namespace OpenPKO.Client.Messages
{
    public static class ServerText
    {
        public static int CountBytes(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            var count = 0;

            foreach (var character in text)
            {
                count += char.IsAscii(character) ? 1 : 2;
            }

            return count;
        }
    }
}
