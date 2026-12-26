using System;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.SeaTrade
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
