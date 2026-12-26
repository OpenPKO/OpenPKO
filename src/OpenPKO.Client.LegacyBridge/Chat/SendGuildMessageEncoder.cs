using System;
using Top.Client.Messages.Chat.Commands;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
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
