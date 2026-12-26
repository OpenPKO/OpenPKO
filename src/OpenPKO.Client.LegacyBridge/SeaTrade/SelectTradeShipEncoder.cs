using System;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.SeaTrade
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
