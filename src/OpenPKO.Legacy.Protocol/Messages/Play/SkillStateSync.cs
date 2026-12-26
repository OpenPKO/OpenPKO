using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillStateSync
    {
        public SkillStateSync(uint serverTime, IReadOnlyList<SkillState> states)
        {
            ServerTime = serverTime;
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public uint ServerTime { get; }

        public IReadOnlyList<SkillState> States { get; }

        public static SkillStateSync ReadOptional(PacketReader packet)
        {
            if (packet.ReadByte() == 0)
            {
                return null;
            }

            var serverTime = packet.ReadUInt();

            return new SkillStateSync(serverTime, SkillState.ReadList(packet));
        }

        public static void WriteOptional(PacketWriter packet, SkillStateSync sync)
        {
            if (sync == null)
            {
                packet.WriteByte(0);

                return;
            }

            packet.WriteByte(1);
            packet.WriteUInt(sync.ServerTime);
            SkillState.WriteList(packet, sync.States);
        }
    }
}
