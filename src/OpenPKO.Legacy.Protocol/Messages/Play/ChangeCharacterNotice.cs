using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class ChangeCharacterNotice : ActionNotice
    {
        public const byte Action = 17;

        public ChangeCharacterNotice(uint worldId, uint packetId, uint mainCharacterId)
            : base(worldId, packetId)
        {
            MainCharacterId = mainCharacterId;
        }

        public override byte ActionType => Action;

        public uint MainCharacterId { get; }

        internal static ChangeCharacterNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new ChangeCharacterNotice(worldId, packetId, packet.ReadUInt());
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteUInt(MainCharacterId);
        }
    }
}
