using System;
using Top.Client.Messages;
using Top.Client.Messages.Guild.Events;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildApplyConfirmAskDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildApplicationPendingEvent(GuildApplyConfirmAskNotice.Read(packet).PendingGuildName);
        }
    }
}
