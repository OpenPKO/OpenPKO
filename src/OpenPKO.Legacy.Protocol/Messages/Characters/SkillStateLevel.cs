using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Characters
{
    public class SkillStateLevel
    {
        public SkillStateLevel(byte id, byte level)
        {
            Id = id;
            Level = level;
        }

        public byte Id { get; }

        public byte Level { get; }

        public static IReadOnlyList<SkillStateLevel> ReadList(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var count = packet.ReadByte();
            var states = new List<SkillStateLevel>(count);

            for (var i = 0; i < count; i++)
            {
                var id = ReadByteOrZero(packet);
                var level = ReadByteOrZero(packet);

                if (id != 0)
                {
                    states.Add(new SkillStateLevel(id, level));
                }
            }

            return states;
        }

        private static byte ReadByteOrZero(PacketReader packet)
        {
            return packet.Remaining > 0 ? packet.ReadByte() : (byte)0;
        }

        public static void WriteList(PacketWriter packet, IReadOnlyList<SkillStateLevel> states)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (states == null)
            {
                throw new ArgumentNullException(nameof(states));
            }

            if (states.Count > byte.MaxValue)
            {
                throw new InvalidDataException($"A list of {states.Count} skill states does not fit a one-byte count.");
            }

            packet.WriteByte((byte)states.Count);

            foreach (var state in states)
            {
                packet.WriteByte(state.Id);
                packet.WriteByte(state.Level);
            }
        }
    }
}
