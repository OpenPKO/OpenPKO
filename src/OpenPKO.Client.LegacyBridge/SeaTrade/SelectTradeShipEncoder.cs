using System;
using Top.Client.Messages.SeaTrade.Commands;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.SeaTrade
{
    public static class SelectTradeShipEncoder
    {
        public static void Encode(SelectTradeShipCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeBoatSelectRequest(command.NpcId, checked((byte)command.ShipIndex)).Write(packet);
        }
    }
}
