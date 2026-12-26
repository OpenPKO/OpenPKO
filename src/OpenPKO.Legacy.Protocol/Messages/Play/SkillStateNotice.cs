using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillStateNotice
    {
        public SkillStateNotice(uint worldId, uint serverTime, IReadOnlyList<SkillState> states)
        {
            WorldId = worldId;
            ServerTime = serverTime;
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public uint WorldId { get; }

        public uint ServerTime { get; }

        public IReadOnlyList<SkillState> States { get; }

        public static SkillStateNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var serverTime = packet.ReadUInt();

            return new SkillStateNotice(worldId, serverTime, SkillState.ReadList(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteUInt(ServerTime);
            SkillState.WriteList(packet, States);
        }
    }
}
