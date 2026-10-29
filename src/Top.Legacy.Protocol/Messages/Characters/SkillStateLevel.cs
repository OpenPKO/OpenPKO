using System;
using System.Collections.Generic;
using System.IO;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Characters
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

            var states = new SkillStateLevel[packet.ReadByte()];

            for (var i = 0; i < states.Length; i++)
            {
                var id = packet.ReadByte();
                states[i] = new SkillStateLevel(id, packet.ReadByte());
            }

            return states;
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
