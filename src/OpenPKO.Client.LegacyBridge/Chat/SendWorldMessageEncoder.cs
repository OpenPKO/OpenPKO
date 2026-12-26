using System;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class SendWorldMessageEncoder
    {
        public static void Encode(SendWorldMessageCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new WorldSayRequest(command.Text).Write(packet);
        }
    }
}
