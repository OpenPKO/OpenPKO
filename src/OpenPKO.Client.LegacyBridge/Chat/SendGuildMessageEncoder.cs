using System;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class SendGuildMessageEncoder
    {
        public static void Encode(SendGuildMessageCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildSayRequest(command.Text).Write(packet);
        }
    }
}
