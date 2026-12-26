using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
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
