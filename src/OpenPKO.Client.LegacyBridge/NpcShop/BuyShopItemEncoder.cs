using System;
using Top.Client.Messages.NpcShop.Commands;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcShop
{
    public static class BuyShopItemEncoder
    {
        public static void Encode(BuyShopItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new TradeBuyRequest(command.NpcId, checked((byte)command.Page), checked((byte)command.Index),
                checked((byte)command.BagSlot), checked((byte)command.Count)).Write(packet);
        }
    }
}
