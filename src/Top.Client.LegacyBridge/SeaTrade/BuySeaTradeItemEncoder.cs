using System;
using Top.Client.Messages.SeaTrade.Commands;
using Top.Client.Messages.SeaTrade.Data;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.SeaTrade
{
    public static class BuySeaTradeItemEncoder
    {
        public static void Encode(BuySeaTradeItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeGoodsBuyRequest(command.NpcId, command.ShipId, (byte)SeaTradeList.Sale,
                checked((byte)command.Index), checked((byte)command.CargoSlot), checked((byte)command.Count))
                .Write(packet);
        }
    }
}
