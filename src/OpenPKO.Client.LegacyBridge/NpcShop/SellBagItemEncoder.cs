using System;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcShop
{
    public static class SellBagItemEncoder
    {
        public static void Encode(SellBagItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeSaleRequest(command.NpcId, checked((byte)command.BagSlot), checked((byte)command.Count))
                .Write(packet);
        }
    }
}
