using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillSourceNotice : ActionNotice
    {
        public const byte Action = 3;

        public const byte EntityTarget = 1;

        public const byte PointTarget = 2;

        public const short FightingState = 0;

        public SkillSourceNotice(uint worldId, uint packetId, byte fightId, short angle, short fightState,
            short stopState, int skillId, int skillTime, byte targetType, uint targetId, Point targetPosition,
            short executionTime, IReadOnlyList<CharacterAttribute> attributes, IReadOnlyList<SkillStateLevel> states)
            : base(worldId, packetId)
        {
            FightId = fightId;
            Angle = angle;
            FightState = fightState;
            StopState = stopState;
            SkillId = skillId;
            SkillTime = skillTime;
            TargetType = targetType;
            TargetId = targetId;
            TargetPosition = targetPosition;
            ExecutionTime = executionTime;
            Attributes = attributes ?? throw new ArgumentNullException(nameof(attributes));
            States = states ?? throw new ArgumentNullException(nameof(states));
        }

        public override byte ActionType => Action;

        public byte FightId { get; }

        public short Angle { get; }

        public short FightState { get; }

        public short StopState { get; }

        public int SkillId { get; }

        public int SkillTime { get; }

        public byte TargetType { get; }

        public uint TargetId { get; }

        public Point TargetPosition { get; }

        public short ExecutionTime { get; }

        public IReadOnlyList<CharacterAttribute> Attributes { get; }

        public IReadOnlyList<SkillStateLevel> States { get; }

        internal static SkillSourceNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var fightId = packet.ReadByte();
            var angle = packet.ReadShort();
            var fightState = packet.ReadShort();
            var stopState = fightState != FightingState ? packet.ReadShort() : (short)0;
            var skillId = packet.ReadInt();
            var skillTime = packet.ReadInt();
            var targetType = packet.ReadByte();
            var targetId = targetType == EntityTarget ? packet.ReadUInt() : 0;
            var targetPosition = targetType is EntityTarget or PointTarget ? packet.ReadPoint() : default;
            var executionTime = packet.ReadShort();
            var attributes = CharacterAttribute.ReadList(packet);

            return new SkillSourceNotice(worldId, packetId, fightId, angle, fightState, stopState, skillId, skillTime,
                targetType, targetId, targetPosition, executionTime, attributes, SkillStateLevel.ReadList(packet));
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(FightId);
            packet.WriteShort(Angle);
            packet.WriteShort(FightState);

            if (FightState != FightingState)
            {
                packet.WriteShort(StopState);
            }

            packet.WriteInt(SkillId);
            packet.WriteInt(SkillTime);
            packet.WriteByte(TargetType);

            if (TargetType == EntityTarget)
            {
                packet.WriteUInt(TargetId);
            }

            if (TargetType is EntityTarget or PointTarget)
            {
                packet.WritePoint(TargetPosition);
            }

            packet.WriteShort(ExecutionTime);
            CharacterAttribute.WriteList(packet, Attributes);
            SkillStateLevel.WriteList(packet, States);
        }
    }
}
