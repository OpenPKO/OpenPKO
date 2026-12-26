using System;
using Top.Client.Messages.Chat.Commands;
using Top.Legacy.Protocol.Messages.Chat;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Chat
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
