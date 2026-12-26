using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillRequest : BeginActionRequest
    {
        public const byte Action = 2;

        public const byte WalkThenCast = 2;

        public SkillRequest(uint worldId, uint packetId, byte moveType, byte fightId, IReadOnlyList<Point> path,
            int skillId, uint targetId, int targetHandle)
            : base(worldId, packetId)
        {
            MoveType = moveType;
            FightId = fightId;
            Path = path ?? throw new ArgumentNullException(nameof(path));
            SkillId = skillId;
            TargetId = targetId;
            TargetHandle = targetHandle;
        }

        public SkillRequest(uint worldId, uint packetId, byte moveType, byte fightId, IReadOnlyList<Point> path,
            int skillId, Point targetPoint)
            : this(worldId, packetId, moveType, fightId, path, skillId, unchecked((uint)targetPoint.X), targetPoint.Y)
        {
        }

        public override byte ActionType => Action;

        public byte MoveType { get; }

        public byte FightId { get; }

        public IReadOnlyList<Point> Path { get; }

        public int SkillId { get; }

        public uint TargetId { get; }

        public int TargetHandle { get; }

        public Point TargetPoint => new Point(unchecked((int)TargetId), TargetHandle);

        internal static SkillRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var moveType = packet.ReadByte();
            var fightId = packet.ReadByte();
            var path = moveType == WalkThenCast ? packet.ReadPoints() : Array.Empty<Point>();
            var skillId = packet.ReadInt();
            var targetId = packet.ReadUInt();

            return new SkillRequest(worldId, packetId, moveType, fightId, path, skillId, targetId, packet.ReadInt());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(MoveType);
            packet.WriteByte(FightId);

            if (MoveType == WalkThenCast)
            {
                packet.WritePoints(Path.ToArray());
            }

            packet.WriteInt(SkillId);
            packet.WriteUInt(TargetId);
            packet.WriteInt(TargetHandle);
        }
    }
}
