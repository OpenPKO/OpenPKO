using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildRankClaimRequest
    {
        public GuildRankClaimRequest(byte rank, int bid)
        {
            Rank = rank;
            Bid = bid;
        }

        public byte Rank { get; }

        public int Bid { get; }

        public static GuildRankClaimRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var rank = packet.ReadByte();

            return new GuildRankClaimRequest(rank, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Rank);
            packet.WriteInt(Bid);
        }
    }
}
