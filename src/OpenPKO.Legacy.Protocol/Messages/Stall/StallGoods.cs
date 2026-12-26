using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallGoods
    {
        public StallGoods(byte grid, uint price, byte count, byte bagSlot)
        {
            Grid = grid;
            Price = price;
            Count = count;
            BagSlot = bagSlot;
        }

        public byte Grid { get; }

        public uint Price { get; }

        public byte Count { get; }

        public byte BagSlot { get; }

        public static StallGoods Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var grid = packet.ReadByte();
            var price = packet.ReadUInt();
            var count = packet.ReadByte();

            return new StallGoods(grid, price, count, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Grid);
            packet.WriteUInt(Price);
            packet.WriteByte(Count);
            packet.WriteByte(BagSlot);
        }
    }
}
