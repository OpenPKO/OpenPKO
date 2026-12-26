using System;
using System.Globalization;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildBankGoldNotice
    {
        public GuildBankGoldNotice(long gold)
        {
            Gold = gold;
        }

        public long Gold { get; }

        public static GuildBankGoldNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var text = packet.ReadString();

            if (!long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var gold))
            {
                throw new InvalidDataException($"The guild bank gold \"{text}\" is not a decimal number.");
            }

            return new GuildBankGoldNotice(gold);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Gold.ToString(CultureInfo.InvariantCulture));
        }
    }
}
