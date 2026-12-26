using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildListPage
    {
        public const int FullPageSize = 20;

        public GuildListPage(IReadOnlyList<GuildListEntry> entries)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));

            if (Entries.Count > FullPageSize)
            {
                throw new ArgumentException($"A guild list page has {FullPageSize} guilds at most.",
                    nameof(entries));
            }
        }

        public IReadOnlyList<GuildListEntry> Entries { get; }

        public bool IsLastPage => Entries.Count < FullPageSize;

        public static GuildListPage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var body = packet.Bytes.Span;

            if (body.Length == 0)
            {
                throw new InvalidDataException("A guild list page has no count.");
            }

            var count = body[^1];

            if (count > FullPageSize)
            {
                throw new InvalidDataException($"A guild list page counts {count} guilds.");
            }

            var entries = new List<GuildListEntry>(count);

            for (var index = 0; index < count; index++)
            {
                entries.Add(GuildListEntry.Read(packet));
            }

            var countSize = count < FullPageSize ? sizeof(int) : sizeof(byte);

            if (packet.Remaining != countSize)
            {
                throw new InvalidDataException(
                    $"A guild list page of {count} guilds has {packet.Remaining} bytes after its guilds.");
            }

            var trailer = countSize == sizeof(int) ? packet.ReadInt() : packet.ReadByte();

            if (trailer != count)
            {
                throw new InvalidDataException($"A guild list page counts {trailer} guilds and has {count}.");
            }

            return new GuildListPage(entries);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            foreach (var entry in Entries)
            {
                entry.Write(packet);
            }

            if (IsLastPage)
            {
                packet.WriteInt(Entries.Count);
            }
            else
            {
                packet.WriteByte((byte)Entries.Count);
            }
        }
    }
}
