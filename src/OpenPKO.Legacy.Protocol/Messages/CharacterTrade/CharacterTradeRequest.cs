using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeRequest
    {
        public CharacterTradeRequest(byte type, uint targetId)
        {
            Type = type;
            TargetId = targetId;
        }

        public byte Type { get; }

        public uint TargetId { get; }

        public static CharacterTradeRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();

            return new CharacterTradeRequest(type, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUInt(TargetId);
        }
    }
}
