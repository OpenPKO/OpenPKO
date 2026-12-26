using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillUpgradeRequest
    {
        public SkillUpgradeRequest(short skillId, byte addedLevels)
        {
            SkillId = skillId;
            AddedLevels = addedLevels;
        }

        public short SkillId { get; }

        public byte AddedLevels { get; }

        public static SkillUpgradeRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new SkillUpgradeRequest(packet.ReadShort(), packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteShort(SkillId);
            packet.WriteByte(AddedLevels);
        }
    }
}
