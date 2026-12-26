using System;
using Top.Client.Messages.Trade.Commands;
using Top.Legacy.Protocol.Messages.CharacterTrade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Trade
{
    public static class PutTradeItemEncoder
    {
        public static void Encode(PutTradeItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CharacterTradeItem(TradeKindMapper.ToTradeType(command.Kind), command.PartnerId,
                CharacterTradeOperation.ItemToTrade, (byte)command.TradeSlot, (byte)command.BagSlot,
                (byte)Math.Clamp(command.Count, 0, byte.MaxValue)).Write(packet);
        }
    }
}
