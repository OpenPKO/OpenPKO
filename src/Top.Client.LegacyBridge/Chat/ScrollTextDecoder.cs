using System;
using Top.Client.Messages;
using Top.Client.Messages.Chat.Events;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class ScrollTextDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var scrollText = ScrollText.Read(packet);

            return new ScrollTextReceivedEvent(scrollText.Text, scrollText.Count);
        }
    }
}
