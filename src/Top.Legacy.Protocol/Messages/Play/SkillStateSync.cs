using System;
using System.Collections.Generic;
using Top.Legacy.Protocol.Messages.Characters;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Play
{
    public class SkillStateSync
    {
        public SkillStateSync(int serverTime, IReadOnlyList<SkillState> states)
        {
            ServerTime = serverTime;
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public int ServerTime { get; }

        public IReadOnlyList<SkillState> States { get; }

        public static SkillStateSync ReadOptional(PacketReader packet)
        {
            if (packet.ReadByte() == 0)
            {
                return null;
            }

            var serverTime = packet.ReadInt();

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
            packet.WriteInt(sync.ServerTime);
            SkillState.WriteList(packet, sync.States);
        }
    }
}
