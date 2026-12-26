using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class AcceptTradeEncoder
    {
        public static void Encode(AcceptTradeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeAccept(TradeKindMapper.ToTradeType(command.Kind), command.RequesterId).Write(packet);
        }
    }
}
