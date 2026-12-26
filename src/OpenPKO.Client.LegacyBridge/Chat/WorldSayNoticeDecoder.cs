using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class WorldSayNoticeDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = WorldSayNotice.Read(packet);

            return new ChatMessageReceivedEvent(ChatChannel.World, notice.SenderName, notice.Text);
        }
    }
}
