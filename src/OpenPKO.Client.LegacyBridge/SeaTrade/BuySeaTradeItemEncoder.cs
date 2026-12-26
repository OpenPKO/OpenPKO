using System;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.SeaTrade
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
