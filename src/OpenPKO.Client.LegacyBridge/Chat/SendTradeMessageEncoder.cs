using System;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Legacy.Protocol.Messages.Chat;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Chat
{
    public static class SendTradeMessageEncoder
    {
        public static void Encode(SendTradeMessageCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeSayRequest(command.Text).Write(packet);
        }
    }
}
