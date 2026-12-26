using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankRequest : BeginActionRequest
    {
        public const byte Action = 31;

        public GuildBankRequest(uint worldId, uint packetId)
            : base(worldId, packetId)
        {
        }

        public override byte ActionType => Action;

        internal static GuildBankRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new GuildBankRequest(worldId, packetId);
        }

        protected override void WriteBody(PacketWriter packet)
        {
        }
    }
}
