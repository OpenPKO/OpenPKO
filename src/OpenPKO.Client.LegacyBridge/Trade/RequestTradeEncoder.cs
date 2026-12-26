using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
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
