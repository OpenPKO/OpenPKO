using System;
using Top.Client.Messages;
using Top.Client.Messages.Chat.Events;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class PrivateSayNoticeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = PrivateSayNotice.Read(packet);

            return new PrivateMessageReceivedEvent(notice.SenderName, notice.TargetName, notice.Text);
        }
    }
}
