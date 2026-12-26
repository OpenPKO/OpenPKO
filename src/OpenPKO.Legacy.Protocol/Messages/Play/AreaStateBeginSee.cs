using System;
using System.Collections.Generic;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class AreaStateBeginSee
    {
        public AreaStateBeginSee(short cellX, short cellY, IReadOnlyList<AreaState> states)
        {
            CellX = cellX;
            CellY = cellY;
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public short CellX { get; }

        public short CellY { get; }

        public IReadOnlyList<AreaState> States { get; }

        public static AreaStateBeginSee Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var cellX = packet.ReadShort();
            var cellY = packet.ReadShort();
            var states = new AreaState[packet.ReadByte()];

            for (var i = 0; i < states.Length; i++)
            {
                var id = packet.ReadByte();

                if (id == AreaState.PlaceholderId)
                {
                    states[i] = new AreaState(id, 0, 0, 0);

                    continue;
                }

                var level = packet.ReadByte();
                var sourceWorldId = packet.ReadUInt();
                states[i] = new AreaState(id, level, sourceWorldId, packet.ReadByte());
            }

            return new AreaStateBeginSee(cellX, cellY, states);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (States.Count > byte.MaxValue)
            {
                throw new InvalidDataException($"A list of {States.Count} area states does not fit a one-byte count.");
            }

            packet.WriteShort(CellX);
            packet.WriteShort(CellY);
            packet.WriteByte((byte)States.Count);

            foreach (var state in States)
            {
                packet.WriteByte(state.Id);

                if (state.IsPlaceholder)
                {
                    continue;
                }

                packet.WriteByte(state.Level);
                packet.WriteUInt(state.SourceWorldId);
                packet.WriteByte(state.FightId);
            }
        }
    }
}
