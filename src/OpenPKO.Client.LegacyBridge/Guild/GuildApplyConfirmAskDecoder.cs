using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
