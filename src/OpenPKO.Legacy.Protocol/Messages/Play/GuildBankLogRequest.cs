using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogRequest : BeginActionRequest
    {
        public const byte Action = 33;

        public GuildBankLogRequest(uint worldId, uint packetId)
            : base(worldId, packetId)
        {
        }

        public override byte ActionType => Action;

        internal static GuildBankLogRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new GuildBankLogRequest(worldId, packetId);
        }

        protected override void WriteBody(PacketWriter packet)
        {
        }
    }
}
