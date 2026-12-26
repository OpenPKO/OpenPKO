using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionLog
    {
        public const byte Pending = 0;
        public const byte Complete = 1;
        public const byte Failure = 2;

        public MissionLog(IReadOnlyList<MissionLogEntry> entries)
        {
            Entries = entries ?? throw new ArgumentNullException(nameof(entries));

            if (entries.Count > byte.MaxValue)
            {
                throw new ArgumentException(
                    $"A mission log counts its missions in one byte, and {entries.Count} were given.");
            }
        }

        public IReadOnlyList<MissionLogEntry> Entries { get; }

        public static MissionLog Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var entries = new MissionLogEntry[packet.ReadByte()];

            for (var entry = 0; entry < entries.Length; entry++)
            {
                var id = packet.ReadUShort();

                entries[entry] = new MissionLogEntry(id, packet.ReadByte());
            }

            return new MissionLog(entries);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte((byte)Entries.Count);

            foreach (var entry in Entries)
            {
                packet.WriteUShort(entry.Id);
                packet.WriteByte(entry.State);
            }
        }
    }
}
