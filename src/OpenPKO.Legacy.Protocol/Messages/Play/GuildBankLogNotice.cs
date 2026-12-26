using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class GuildBankLogNotice : ActionNotice
    {
        public const byte Action = 33;

        public GuildBankLogNotice(uint worldId, uint packetId, ushort entryCount, GuildBankLogPage page)
            : base(worldId, packetId)
        {
            EntryCount = entryCount;
            Page = page ?? throw new ArgumentNullException(nameof(page));
        }

        public override byte ActionType => Action;

        public ushort EntryCount { get; }

        public GuildBankLogPage Page { get; }

        internal static GuildBankLogNotice ReadBody(uint worldId, uint packetId, PacketReader packet)
        {
            return new GuildBankLogNotice(worldId, packetId, packet.ReadUShort(), GuildBankLogPage.Read(packet));
        }

        protected override void WriteBody(PacketWriter packet)
        {
            packet.WriteUShort(EntryCount);
            Page.Write(packet);
        }
    }
}
