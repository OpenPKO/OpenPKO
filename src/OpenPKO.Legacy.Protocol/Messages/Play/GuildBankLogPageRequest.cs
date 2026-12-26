using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogPageRequest : BeginActionRequest
    {
        public const byte Action = 32;

        public GuildBankLogPageRequest(uint worldId, uint packetId, ushort entryCount)
            : base(worldId, packetId)
        {
            EntryCount = entryCount;
        }

        public override byte ActionType => Action;

        public ushort EntryCount { get; }

        internal static GuildBankLogPageRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new GuildBankLogPageRequest(worldId, packetId, packet.ReadUShort());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteUShort(EntryCount);
        }
    }
}
