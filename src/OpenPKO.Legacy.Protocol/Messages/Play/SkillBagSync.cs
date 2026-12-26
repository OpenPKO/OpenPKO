using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillBagSync
    {
        public SkillBagSync(uint worldId, short defaultSkillId, byte syncType, IReadOnlyList<SkillSlot> skills)
        {
            WorldId = worldId;
            DefaultSkillId = defaultSkillId;
            SyncType = syncType;
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
        }

        public uint WorldId { get; }

        public short DefaultSkillId { get; }

        public byte SyncType { get; }

        public IReadOnlyList<SkillSlot> Skills { get; }

        public static SkillBagSync Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var defaultSkillId = packet.ReadShort();
            var syncType = packet.ReadByte();

            return new SkillBagSync(worldId, defaultSkillId, syncType, SkillSlot.ReadList(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteShort(DefaultSkillId);
            packet.WriteByte(SyncType);
            SkillSlot.WriteList(packet, Skills);
        }
    }
}
