using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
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
