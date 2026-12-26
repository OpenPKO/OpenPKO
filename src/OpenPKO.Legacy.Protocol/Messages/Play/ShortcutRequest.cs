using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class ShortcutRequest : BeginActionRequest
    {
        public const byte Action = 25;

        public ShortcutRequest(uint worldId, uint packetId, byte index, byte type, short gridId)
            : base(worldId, packetId)
        {
            Index = index;
            Type = type;
            GridId = gridId;
        }

        public override byte ActionType => Action;

        public byte Index { get; }

        public byte Type { get; }

        public short GridId { get; }

        internal static ShortcutRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new ShortcutRequest(worldId, packetId, packet.ReadByte(), packet.ReadByte(), packet.ReadShort());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(Index);
            packet.WriteByte(Type);
            packet.WriteShort(GridId);
        }
    }
}
