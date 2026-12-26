using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillTargetNotice : ActionNotice
    {
        public const byte Action = 4;

        public SkillTargetNotice(uint worldId, uint packetId, SkillFire fire, FightResult target, bool isCritical,
            bool isMissed, Point? knockBackPosition, FightResult source)
            : base(worldId, packetId)
        {
            Fire = fire ?? throw new ArgumentNullException(nameof(fire));
            Target = target ?? throw new ArgumentNullException(nameof(target));
            IsCritical = isCritical;
            IsMissed = isMissed;
            KnockBackPosition = knockBackPosition;
            Source = source;
        }

        public override byte ActionType => Action;

        public SkillFire Fire { get; }

        public FightResult Target { get; }

        public bool IsCritical { get; }

        public bool IsMissed { get; }

        public Point? KnockBackPosition { get; }

        public FightResult Source { get; }

        internal static SkillTargetNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var fightId = packet.ReadByte();
            var targetFightState = packet.ReadShort();
            var isCritical = packet.ReadByte() != 0;
            var isMissed = packet.ReadByte() != 0;
            var knockBackPosition = packet.ReadByte() != 0 ? packet.ReadPoint() : (Point?)null;
            var sourceId = packet.ReadUInt();
            var sourcePosition = packet.ReadPoint();
            var skillId = packet.ReadInt();
            var skillTarget = packet.ReadPoint();
            var fire = new SkillFire(fightId, sourceId, sourcePosition, skillId, skillTarget, packet.ReadShort());
            var target = FightResult.ReadAfterState(targetFightState, packet);
            var source = packet.ReadByte() != 0 ? FightResult.ReadAfterState(packet.ReadShort(), packet) : null;

            return new SkillTargetNotice(worldId, packetId, fire, target, isCritical, isMissed, knockBackPosition,
                source);
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(Fire.FightId);
            packet.WriteShort(Target.FightState);
            packet.WriteByte(IsCritical ? (byte)1 : (byte)0);
            packet.WriteByte(IsMissed ? (byte)1 : (byte)0);

            if (KnockBackPosition is { } knockBackPosition)
            {
                packet.WriteByte(1);
                packet.WritePoint(knockBackPosition);
            }
            else
            {
                packet.WriteByte(0);
            }

            packet.WriteUInt(Fire.SourceId);
            packet.WritePoint(Fire.SourcePosition);
            packet.WriteInt(Fire.SkillId);
            packet.WritePoint(Fire.SkillTarget);
            packet.WriteShort(Fire.ExecutionTime);
            Target.WriteAfterState(packet);

            if (Source == null)
            {
                packet.WriteByte(0);

                return;
            }

            packet.WriteByte(1);
            packet.WriteShort(Source.FightState);
            Source.WriteAfterState(packet);
        }
    }
}
