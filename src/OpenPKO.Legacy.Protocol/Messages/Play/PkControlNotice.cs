using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class PkControlNotice : ActionNotice
    {
        public const byte Action = 22;

        public PkControlNotice(uint worldId, uint packetId, byte pkControl)
            : base(worldId, packetId)
        {
            PkControl = pkControl;
        }

        public override byte ActionType => Action;

        public byte PkControl { get; }

        internal static PkControlNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new PkControlNotice(worldId, packetId, packet.ReadByte());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteByte(PkControl);
        }
    }
}
