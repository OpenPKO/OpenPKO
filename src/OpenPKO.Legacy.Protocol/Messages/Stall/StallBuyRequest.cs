using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallBuyRequest
    {
        public StallBuyRequest(uint sellerId, byte grid, byte count, byte bagSlot)
        {
            SellerId = sellerId;
            Grid = grid;
            Count = count;
            BagSlot = bagSlot;
        }

        public uint SellerId { get; }

        public byte Grid { get; }

        public byte Count { get; }

        public byte BagSlot { get; }

        public static StallBuyRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sellerId = packet.ReadUInt();
            var grid = packet.ReadByte();
            var count = packet.ReadByte();

            return new StallBuyRequest(sellerId, grid, count, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(SellerId);
            packet.WriteByte(Grid);
            packet.WriteByte(Count);
            packet.WriteByte(BagSlot);
        }
    }
}
