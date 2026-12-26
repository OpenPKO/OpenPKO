using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class CloseBankRequest : BeginActionRequest
    {
        public const byte Action = 27;

        public CloseBankRequest(uint worldId, uint packetId)
            : base(worldId, packetId)
        {
        }

        public override byte ActionType => Action;

        internal static CloseBankRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new CloseBankRequest(worldId, packetId);
        }

        protected override void WriteBody(PacketWriter packet)
        {
        }
    }
}
