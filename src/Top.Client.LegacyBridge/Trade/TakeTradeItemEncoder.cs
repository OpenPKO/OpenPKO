using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class TakeTradeItemEncoder
    {
        public static void Encode(TakeTradeItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeItem(TradeKindMapper.ToTradeType(command.Kind), command.PartnerId,
                CharacterTradeOperation.ItemToBag, (byte)command.TradeSlot, (byte)command.BagSlot, 0).Write(packet);
        }
    }
}
