using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class LeanRequest : BeginActionRequest
    {
        public const byte Action = 16;

        public LeanRequest(uint worldId, uint packetId, int pose, int angle, Point position, int height)
            : base(worldId, packetId)
        {
            Pose = pose;
            Angle = angle;
            Position = position;
            Height = height;
        }

        public override byte ActionType => Action;

        public int Pose { get; }

        public int Angle { get; }

        public Point Position { get; }

        public int Height { get; }

        internal static LeanRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var pose = packet.ReadInt();
            var angle = packet.ReadInt();
            var position = packet.ReadPoint();

            return new LeanRequest(worldId, packetId, pose, angle, position, packet.ReadInt());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteInt(Pose);
            packet.WriteInt(Angle);
            packet.WritePoint(Position);
            packet.WriteInt(Height);
        }
    }
}
