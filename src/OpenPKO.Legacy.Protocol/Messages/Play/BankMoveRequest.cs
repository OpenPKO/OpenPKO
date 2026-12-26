using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class BankMoveRequest : BeginActionRequest
    {
        public const byte Action = 26;

        public BankMoveRequest(uint worldId, uint packetId, BankMove move)
            : base(worldId, packetId)
        {
            Move = move ?? throw new ArgumentNullException(nameof(move));
        }

        public override byte ActionType => Action;

        public BankMove Move { get; }

        internal static BankMoveRequest ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new BankMoveRequest(worldId, packetId, BankMove.Read(packet));
        }

        protected override void WriteBody(PacketWriter packet)
        {
            Move.Write(packet);
        }
    }
}
