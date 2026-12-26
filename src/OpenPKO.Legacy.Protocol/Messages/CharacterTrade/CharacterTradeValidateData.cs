using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeValidateData
    {
        public CharacterTradeValidateData(byte type, uint partnerId)
        {
            Type = type;
            PartnerId = partnerId;
        }

        public byte Type { get; }

        public uint PartnerId { get; }

        public static CharacterTradeValidateData Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();

            return new CharacterTradeValidateData(type, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUInt(PartnerId);
        }
    }
}
