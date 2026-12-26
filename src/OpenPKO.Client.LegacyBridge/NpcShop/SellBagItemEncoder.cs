using System;
using Top.Client.Messages.NpcShop.Commands;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcShop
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
