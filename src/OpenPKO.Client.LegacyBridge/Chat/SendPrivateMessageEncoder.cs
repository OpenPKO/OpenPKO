using System;
using Top.Client.Messages.Chat.Commands;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
{
    public static class SendPrivateMessageEncoder
    {
        public static void Encode(SendPrivateMessageCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new PrivateSayRequest(command.TargetName, command.Text).Write(packet);
        }
    }
}
