using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeCancelNotice
    {
        public const ushort SubCommand = 813;

        public CharacterTradeCancelNotice(uint cancellerId)
        {
            CancellerId = cancellerId;
        }

        public uint CancellerId { get; }

        public static CharacterTradeCancelNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade cancel notice");

            return new CharacterTradeCancelNotice(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteUInt(CancellerId);
        }
    }
}
