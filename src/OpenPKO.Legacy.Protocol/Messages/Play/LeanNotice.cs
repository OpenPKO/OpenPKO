using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class LeanNotice : ActionNotice
    {
        public const byte Action = 16;

        public const byte LeaningState = 0;

        public LeanNotice(uint worldId, uint packetId, byte state, int pose, int angle, Point position, int height)
            : base(worldId, packetId)
        {
            State = state;
            Pose = pose;
            Angle = angle;
            Position = position;
            Height = height;
        }

        public override byte ActionType => Action;

        public byte State { get; }

        public int Pose { get; }

        public int Angle { get; }

        public Point Position { get; }

        public int Height { get; }

        internal static LeanNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var state = packet.ReadByte();

            if (state != LeaningState)
            {
                return new LeanNotice(worldId, packetId, state, 0, 0, default, 0);
            }

            var pose = packet.ReadInt();
            var angle = packet.ReadInt();
            var position = packet.ReadPoint();

            return new LeanNotice(worldId, packetId, state, pose, angle, position, packet.ReadInt());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(State);

            if (State != LeaningState)
            {
                return;
            }

            packet.WriteInt(Pose);
            packet.WriteInt(Angle);
            packet.WritePoint(Position);
            packet.WriteInt(Height);
        }
    }
}
