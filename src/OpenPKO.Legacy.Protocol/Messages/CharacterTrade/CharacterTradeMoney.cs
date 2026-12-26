using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeMoney
    {
        public CharacterTradeMoney(byte type, uint partnerId, byte operation, byte currency, uint amount)
        {
            Type = type;
            PartnerId = partnerId;
            Operation = operation;
            Currency = currency;
            Amount = amount;
        }

        public byte Type { get; }

        public uint PartnerId { get; }

        public byte Operation { get; }

        public byte Currency { get; }

        public uint Amount { get; }

        public static CharacterTradeMoney Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();
            var partnerId = packet.ReadUInt();
            var operation = packet.ReadByte();
            var currency = packet.ReadByte();

            return new CharacterTradeMoney(type, partnerId, operation, currency, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUInt(PartnerId);
            packet.WriteByte(Operation);
            packet.WriteByte(Currency);
            packet.WriteUInt(Amount);
        }
    }
}
