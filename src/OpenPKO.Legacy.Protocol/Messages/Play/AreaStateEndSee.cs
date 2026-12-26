using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class AreaStateEndSee
    {
        public AreaStateEndSee(short cellX, short cellY)
        {
            CellX = cellX;
            CellY = cellY;
        }

        public short CellX { get; }

        public short CellY { get; }

        public static AreaStateEndSee Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var cellX = packet.ReadShort();

            return new AreaStateEndSee(cellX, packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteShort(CellX);
            packet.WriteShort(CellY);
        }
    }
}
