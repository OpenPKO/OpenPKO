using System;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class BroadcastDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new BroadcastReceivedEvent(Broadcast.Read(packet).Text);
        }
    }
}
