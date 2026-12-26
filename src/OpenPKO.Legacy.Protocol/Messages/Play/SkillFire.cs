using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillFire
    {
        public SkillFire(byte fightId, uint sourceId, Point sourcePosition, int skillId, Point skillTarget,
            short executionTime)
        {
            FightId = fightId;
            SourceId = sourceId;
            SourcePosition = sourcePosition;
            SkillId = skillId;
            SkillTarget = skillTarget;
            ExecutionTime = executionTime;
        }

        public byte FightId { get; }

        public uint SourceId { get; }

        public Point SourcePosition { get; }

        public int SkillId { get; }

        public Point SkillTarget { get; }

        public short ExecutionTime { get; }
    }
}
