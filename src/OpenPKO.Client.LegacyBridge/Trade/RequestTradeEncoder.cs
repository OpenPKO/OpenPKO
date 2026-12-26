using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class RequestTradeEncoder
    {
        public static void Encode(RequestTradeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeRequest(TradeKindMapper.ToTradeType(command.Kind), command.TargetId).Write(packet);
        }
    }
}
