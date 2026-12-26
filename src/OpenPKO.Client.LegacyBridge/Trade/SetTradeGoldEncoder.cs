using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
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
