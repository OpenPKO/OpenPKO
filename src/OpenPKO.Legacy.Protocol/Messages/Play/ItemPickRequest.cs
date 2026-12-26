using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class ItemPickRequest : BeginActionRequest
    {
        public const byte Action = 8;

        public ItemPickRequest(uint worldId, uint packetId, uint itemWorldId, int itemHandle)
            : base(worldId, packetId)
        {
            ItemWorldId = itemWorldId;
            ItemHandle = itemHandle;
        }

        public override byte ActionType => Action;

        public uint ItemWorldId { get; }

        public int ItemHandle { get; }

        internal static ItemPickRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            var itemWorldId = packet.ReadUInt();

            return new ItemPickRequest(worldId, packetId, itemWorldId, packet.ReadInt());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteUInt(ItemWorldId);
            packet.WriteInt(ItemHandle);
        }
    }
}
