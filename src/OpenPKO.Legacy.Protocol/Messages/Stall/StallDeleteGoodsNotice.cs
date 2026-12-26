using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallDeleteGoodsNotice
    {
        public StallDeleteGoodsNotice(uint sellerId, byte grid, byte count)
        {
            SellerId = sellerId;
            Grid = grid;
            Count = count;
        }

        public uint SellerId { get; }

        public byte Grid { get; }

        public byte Count { get; }

        public static StallDeleteGoodsNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sellerId = packet.ReadUInt();
            var grid = packet.ReadByte();

            return new StallDeleteGoodsNotice(sellerId, grid, packet.ReadByte());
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
        }
    }
}
