using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class ConfirmTradeEncoder
    {
        public static void Encode(ConfirmTradeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeValidate(TradeKindMapper.ToTradeType(command.Kind), command.PartnerId).Write(packet);
        }
    }
}
