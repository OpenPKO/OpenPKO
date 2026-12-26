using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeRequestNotice
    {
        public const ushort SubCommand = 812;

        public CharacterTradeRequestNotice(byte type, uint requesterId)
        {
            Type = type;
            RequesterId = requesterId;
        }

        public byte Type { get; }

        public uint RequesterId { get; }

        public static CharacterTradeRequestNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade request notice");

            var type = packet.ReadByte();

            return new CharacterTradeRequestNotice(type, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteByte(Type);
            packet.WriteUInt(RequesterId);
        }
    }
}
