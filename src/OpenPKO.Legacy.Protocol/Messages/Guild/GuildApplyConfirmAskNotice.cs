using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildApplyConfirmAskNotice
    {
        public GuildApplyConfirmAskNotice(string pendingGuildName)
        {
            PendingGuildName = pendingGuildName ?? throw new ArgumentNullException(nameof(pendingGuildName));
        }

        public string PendingGuildName { get; }

        public static GuildApplyConfirmAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildApplyConfirmAskNotice(packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(PendingGuildName);
        }
    }
}
