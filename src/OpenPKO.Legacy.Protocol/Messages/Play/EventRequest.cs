using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class EventRequest : BeginActionRequest
    {
        public const byte Action = 18;

        public EventRequest(uint worldId, uint packetId, uint targetId, int targetHandle, ushort eventId)
            : base(worldId, packetId)
        {
            TargetId = targetId;
            TargetHandle = targetHandle;
            EventId = eventId;
        }

        public override byte ActionType => Action;

        public uint TargetId { get; }

        public int TargetHandle { get; }

        public ushort EventId { get; }

        internal static EventRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var targetId = packet.ReadUInt();
            var targetHandle = packet.ReadInt();

            return new EventRequest(worldId, packetId, targetId, targetHandle, packet.ReadUShort());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteUInt(TargetId);
            packet.WriteInt(TargetHandle);
            packet.WriteUShort(EventId);
        }
    }
}
