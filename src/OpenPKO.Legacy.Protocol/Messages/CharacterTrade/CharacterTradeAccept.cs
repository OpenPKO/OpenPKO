using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeAccept
    {
        public CharacterTradeAccept(byte type, uint requesterId)
        {
            Type = type;
            RequesterId = requesterId;
        }

        public byte Type { get; }

        public uint RequesterId { get; }

        public static CharacterTradeAccept Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();

            return new CharacterTradeAccept(type, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUInt(RequesterId);
        }
    }
}
