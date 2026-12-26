using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Friends
{
    public class GmInfo
    {
        public const byte Start = 1;
        public const byte Add = 2;
        public const byte Delete = 3;
        public const byte Online = 4;
        public const byte Offline = 5;

        private GmInfo(byte kind, IReadOnlyList<GmInfoEntry> entries, string group, GmInfoMember member,
            uint characterId)
        {
            Kind = kind;
            Entries = entries;
            Group = group;
            Member = member;
            CharacterId = characterId;
        }

        public byte Kind { get; }

        public IReadOnlyList<GmInfoEntry> Entries { get; }

        public string Group { get; }

        public GmInfoMember Member { get; }

        public uint CharacterId { get; }

        public static GmInfo Started(IReadOnlyList<GmInfoEntry> entries)
        {
            if (entries == null)
            {
                throw new ArgumentNullException(nameof(entries));
            }

            if (entries.Count > byte.MaxValue)
            {
                throw new ArgumentException(
                    $"A GM list counts its entries in one byte and {entries.Count} were given.", nameof(entries));
            }

            return new GmInfo(Start, entries, string.Empty, null, 0);
        }

        public static GmInfo Added(string group, GmInfoMember member)
        {
            return new GmInfo(Add, Array.Empty<GmInfoEntry>(), group ?? throw new ArgumentNullException(nameof(group)),
                member ?? throw new ArgumentNullException(nameof(member)), member.CharacterId);
        }

        public static GmInfo Changed(byte kind, uint characterId)
        {
            if (kind != Delete && kind != Online && kind != Offline)
            {
                throw new ArgumentException(
                    $"A GM change is a delete, an online or an offline, and kind {kind} was given.", nameof(kind));
            }

            return new GmInfo(kind, Array.Empty<GmInfoEntry>(), string.Empty, null, characterId);
        }

        public static GmInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var kind = packet.ReadByte();

            switch (kind)
            {
                case Start:
                    var entries = new GmInfoEntry[packet.ReadByte()];

                    for (var entry = 0; entry < entries.Length; entry++)
                    {
                        entries[entry] = GmInfoEntry.Read(packet);
                    }

                    return Started(entries);
                case Add:
                    var group = packet.ReadString();

                    return Added(group, GmInfoMember.Read(packet));
                case Delete:
                case Online:
                case Offline:
                    return Changed(kind, packet.ReadUInt());
                default:
                    throw new InvalidDataException(
                        $"A GM info is a start, an add, a delete, an online or an offline, and this one has kind {kind}.");
            }
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Kind);

            switch (Kind)
            {
                case Start:
                    packet.WriteByte((byte)Entries.Count);

                    foreach (var entry in Entries)
                    {
                        entry.Write(packet);
                    }

                    break;
                case Add:
                    packet.WriteString(Group);
                    Member.Write(packet);

                    break;
                default:
                    packet.WriteUInt(CharacterId);

                    break;
            }
        }
    }
}
