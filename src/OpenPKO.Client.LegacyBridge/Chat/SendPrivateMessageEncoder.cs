using System;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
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
