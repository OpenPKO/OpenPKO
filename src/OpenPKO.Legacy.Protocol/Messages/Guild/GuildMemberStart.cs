using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberStart
    {
        public const int PageSize = 20;

        private const int TailSize = sizeof(int) + sizeof(byte);

        public GuildMemberStart(GuildHeader header, IReadOnlyList<GuildMemberInfo> members, int pageIndex)
        {
            if (members == null)
            {
                throw new ArgumentNullException(nameof(members));
            }

            if (members.Count > byte.MaxValue)
            {
                throw new ArgumentException(
                    $"A guild member start counts its rows in one byte and {members.Count} were given.",
                    nameof(members));
            }

            Header = header;
            Members = members;
            PageIndex = pageIndex;
        }

        public GuildHeader Header { get; }

        public IReadOnlyList<GuildMemberInfo> Members { get; }

        public int PageIndex { get; }

        public bool IsLastPage => Members.Count < PageSize;

        public static GuildMemberStart Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            GuildMemberSubType.Expect(packet, GuildMemberSubType.Start, "guild member start");

            if (packet.Remaining < TailSize)
            {
                throw new InvalidDataException(
                    $"A guild member start ends with {TailSize} bytes of page index and row count and has {packet.Remaining} bytes.");
            }

            var tail = packet.Bytes.Span[^TailSize..];
            var pageIndex = BinaryPrimitives.ReadInt32BigEndian(tail);
            var header = pageIndex == 0 && packet.Remaining > TailSize ? GuildHeader.Read(packet) : null;
            var members = new GuildMemberInfo[tail[sizeof(int)]];

            for (var member = 0; member < members.Length; member++)
            {
                members[member] = GuildMemberInfo.Read(packet);
            }

            if (packet.Remaining != TailSize)
            {
                throw new InvalidDataException(
                    $"A guild member start has {packet.Remaining - TailSize} bytes between its rows and its page index.");
            }

            packet.Skip(TailSize);

            return new GuildMemberStart(header, members, pageIndex);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(GuildMemberSubType.Start);
            Header?.Write(packet);

            foreach (var member in Members)
            {
                member.Write(packet);
            }

            packet.WriteInt(PageIndex);
            packet.WriteByte((byte)Members.Count);
        }
    }
}
