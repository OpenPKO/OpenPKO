using System;
using Top.Client.Messages.SeaTrade.Commands;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.SeaTrade
{
    public static class SellCargoItemEncoder
    {
        public static void Encode(SellCargoItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeGoodsSaleRequest(command.NpcId, command.ShipId, checked((byte)command.CargoSlot),
                checked((byte)command.Count)).Write(packet);
        }
    }
}
