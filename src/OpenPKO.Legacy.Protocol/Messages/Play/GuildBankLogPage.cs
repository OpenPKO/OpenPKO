using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogPage
    {
        public const int EntryLimit = 13;

        private const short EndMark = 9;

        public GuildBankLogPage(IReadOnlyList<GuildBankLogEntry> entries)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));

            if (entries.Count > EntryLimit)
            {
                throw new ArgumentException($"A page has {EntryLimit} entries at most.", nameof(entries));
            }
        }

        public IReadOnlyList<GuildBankLogEntry> Entries { get; }

        public static GuildBankLogPage Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var entries = new List<GuildBankLogEntry>();

            while (entries.Count < EntryLimit)
            {
                var type = packet.ReadShort();

                if (type == EndMark)
                {
                    break;
                }

                var time = packet.ReadLong();
                var value = packet.ReadLong();
                var count = packet.ReadShort();

                entries.Add(new GuildBankLogEntry(type, time, value, count, packet.ReadShort()));
            }

            return new GuildBankLogPage(entries);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            foreach (var entry in Entries)
            {
                packet.WriteShort(entry.Type);
                packet.WriteLong(entry.Time);
                packet.WriteLong(entry.Value);
                packet.WriteShort(entry.Count);
                packet.WriteShort(entry.CharacterId);
            }

            if (Entries.Count < EntryLimit)
            {
                packet.WriteShort(EndMark);
            }
        }
    }
}
