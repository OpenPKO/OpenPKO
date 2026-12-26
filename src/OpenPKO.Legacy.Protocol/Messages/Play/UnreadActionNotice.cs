using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class UnreadActionNotice : ActionNotice
    {
        public UnreadActionNotice(uint worldId, uint packetId, byte actionType)
            : base(worldId, packetId)
        {
            ActionType = actionType;
        }

        public override byte ActionType { get; }

        protected override void WriteBody(PacketWriter packet)
        {
        }
    }
}
