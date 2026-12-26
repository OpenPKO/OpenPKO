using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildChallengeEntry
    {
        public const byte EmptyRank = 0;

        public static readonly GuildChallengeEntry Empty = new(EmptyRank, false, string.Empty, string.Empty, 0);

        public GuildChallengeEntry(byte rank, bool isClosed, string holderGuildName, string challengerGuildName,
            int bid)
        {
            Rank = rank;
            IsClosed = isClosed;
            HolderGuildName = holderGuildName ?? throw new ArgumentNullException(nameof(holderGuildName));
            ChallengerGuildName = challengerGuildName ?? throw new ArgumentNullException(nameof(challengerGuildName));
            Bid = bid;
        }

        public byte Rank { get; }

        public bool IsClosed { get; }

        public string HolderGuildName { get; }

        public string ChallengerGuildName { get; }

        public int Bid { get; }

        public static GuildChallengeEntry Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var rank = packet.ReadByte();

            if (rank == EmptyRank)
            {
                return Empty;
            }

            var isClosed = packet.ReadByte() != 0;
            var holderGuildName = packet.ReadString();
            var challengerGuildName = packet.ReadString();

            return new GuildChallengeEntry(rank, isClosed, holderGuildName, challengerGuildName, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Rank);

            if (Rank == EmptyRank)
            {
                return;
            }

            packet.WriteByte(IsClosed ? (byte)1 : (byte)0);
            packet.WriteString(HolderGuildName);
            packet.WriteString(ChallengerGuildName);
            packet.WriteInt(Bid);
        }
    }
}
