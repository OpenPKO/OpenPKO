using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class StopStateRequest : BeginActionRequest
    {
        public const byte Action = 20;

        public StopStateRequest(uint worldId, uint packetId, short stateId)
            : base(worldId, packetId)
        {
            StateId = stateId;
        }

        public override byte ActionType => Action;

        public short StateId { get; }

        internal static StopStateRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new StopStateRequest(worldId, packetId, packet.ReadShort());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteShort(StateId);
        }
    }
}
