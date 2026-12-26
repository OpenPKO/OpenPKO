using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeItem
    {
        public CharacterTradeItem(byte type, uint partnerId, byte operation, byte tradeSlot, byte bagSlot, byte count)
        {
            Type = type;
            PartnerId = partnerId;
            Operation = operation;
            TradeSlot = tradeSlot;
            BagSlot = bagSlot;
            Count = count;
        }

        public byte Type { get; }

        public uint PartnerId { get; }

        public byte Operation { get; }

        public byte TradeSlot { get; }

        public byte BagSlot { get; }

        public byte Count { get; }

        public static CharacterTradeItem Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();
            var partnerId = packet.ReadUInt();
            var operation = packet.ReadByte();
            var tradeSlot = packet.ReadByte();
            var bagSlot = packet.ReadByte();

            return new CharacterTradeItem(type, partnerId, operation, tradeSlot, bagSlot, packet.ReadByte());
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
            packet.WriteByte(TradeSlot);
            packet.WriteByte(BagSlot);
            packet.WriteByte(Count);
        }
    }
}
