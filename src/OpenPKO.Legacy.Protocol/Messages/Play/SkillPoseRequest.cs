using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class SkillPoseRequest : BeginActionRequest
    {
        public const byte Action = 21;

        public SkillPoseRequest(uint worldId, uint packetId, short angle, short pose)
            : base(worldId, packetId)
        {
            Angle = angle;
            Pose = pose;
        }

        public override byte ActionType => Action;

        public short Angle { get; }

        public short Pose { get; }

        internal static SkillPoseRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var angle = packet.ReadShort();

            return new SkillPoseRequest(worldId, packetId, angle, packet.ReadShort());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteShort(Angle);
            packet.WriteShort(Pose);
        }
    }
}
