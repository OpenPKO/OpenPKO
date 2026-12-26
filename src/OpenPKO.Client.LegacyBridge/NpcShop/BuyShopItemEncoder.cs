using System;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcShop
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
