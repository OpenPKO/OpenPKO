using System;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Trade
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
