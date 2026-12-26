using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallOpenRequest
    {
        public StallOpenRequest(uint sellerId)
        {
            SellerId = sellerId;
        }

        public uint SellerId { get; }

        public static StallOpenRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new StallOpenRequest(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(SellerId);
        }
    }
}
