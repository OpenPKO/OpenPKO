using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildChallengeList
    {
        public const int RankCount = 3;

        public GuildChallengeList(bool isLeader, IReadOnlyList<GuildChallengeEntry> entries)
        {
            IsLeader = isLeader;
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));

            if (Entries.Count != RankCount)
            {
                throw new ArgumentException($"A guild challenge list has {RankCount} ranks.", nameof(entries));
            }
        }

        public bool IsLeader { get; }

        public IReadOnlyList<GuildChallengeEntry> Entries { get; }

        public static GuildChallengeList Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.Remaining == 0)
            {
                return new GuildChallengeList(false, Enumerable.Repeat(GuildChallengeEntry.Empty, RankCount).ToList());
            }

            var isLeader = packet.ReadByte() != 0;
            var entries = new List<GuildChallengeEntry>(RankCount);

            for (var index = 0; index < RankCount; index++)
            {
                entries.Add(GuildChallengeEntry.Read(packet));
            }

            return new GuildChallengeList(isLeader, entries);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsLeader ? (byte)1 : (byte)0);

            foreach (var entry in Entries)
            {
                entry.Write(packet);
            }
        }
    }
}
