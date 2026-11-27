using System;
using Top.Client.Messages;
using Top.Client.Messages.Chat.Events;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class GuildNoticeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new SystemMessageReceivedEvent(GuildNotice.Read(packet).Text);
        }
    }
}
