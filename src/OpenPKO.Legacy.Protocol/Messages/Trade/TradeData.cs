using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeData
    {
        public TradeData(uint npcId, byte page, byte index, ushort itemId, ushort count, uint price)
        {
            NpcId = npcId;
            Page = page;
            Index = index;
            ItemId = itemId;
            Count = count;
            Price = price;
        }

        public uint NpcId { get; }

        public byte Page { get; }

        public byte Index { get; }

        public ushort ItemId { get; }

        public ushort Count { get; }

        public uint Price { get; }

        public static TradeData Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var page = packet.ReadByte();
            var index = packet.ReadByte();
            var itemId = packet.ReadUShort();
            var count = packet.ReadUShort();

            return new TradeData(npcId, page, index, itemId, count, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteByte(Page);
            packet.WriteByte(Index);
            packet.WriteUShort(ItemId);
            packet.WriteUShort(Count);
            packet.WriteUInt(Price);
        }
    }
}
