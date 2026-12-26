using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogPageNotice : ActionNotice
    {
        public const byte Action = 32;

        public GuildBankLogPageNotice(uint worldId, uint packetId, GuildBankLogPage page)
            : base(worldId, packetId)
        {
            Page = page ?? throw new ArgumentNullException(nameof(page));
        }

        public override byte ActionType => Action;

        public GuildBankLogPage Page { get; }

        internal static GuildBankLogPageNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new GuildBankLogPageNotice(worldId, packetId, GuildBankLogPage.Read(packet));
        }

        protected override void WriteBody(PacketWriter packet)
        {
            Page.Write(packet);
        }
    }
}
