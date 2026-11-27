using System;
using Top.Client.Messages;
using Top.Client.Messages.Chat;
using Top.Client.Messages.Chat.Events;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class GuildSayNoticeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = GuildSayNotice.Read(packet);

            return new ChatMessageReceivedEvent(ChatChannel.Guild, notice.SenderName, notice.Text);
        }
    }
}
