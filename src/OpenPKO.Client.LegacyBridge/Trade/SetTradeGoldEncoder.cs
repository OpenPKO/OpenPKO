using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class SetTradeGoldEncoder
    {
        public static void Encode(SetTradeGoldCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeMoney(TradeKindMapper.ToTradeType(command.Kind), command.PartnerId,
                CharacterTradeOperation.MoneyToTrade, CharacterTradeCurrency.Gold,
                (uint)Math.Clamp(command.Gold, 0, uint.MaxValue)).Write(packet);
        }
    }
}
