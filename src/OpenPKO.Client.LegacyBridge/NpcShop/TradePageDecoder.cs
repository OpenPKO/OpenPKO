using System;
using System.Linq;
using OpenPKO.Client.LegacyBridge.SeaTrade;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.NpcShop.Data;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.NpcShop
{
    public static class TradePageDecoder
    {
        public static IServerEvent? Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = TradePage.Read(packet);

            if (page.TradeType == TradePage.GoodsType)
            {
                return SeaTradeDecoder.ToOpened(page);
            }

            if (page.TradeType is not (TradePage.SaleType or TradePage.BuyType))
            {
                return null;
            }

            var pages = page.Pages
                .Where(items => items.ItemType <= TradePage.SynthesisPage)
                .Select(items => new NpcShopPage((NpcShopPageKind)items.ItemType,
                    items.ItemIds.Select(id => id == TradePage.NoItem ? null : (int?)id).ToArray()))
                .ToArray();

            return new NpcShopOpenedEvent(page.NpcId, pages);
        }
    }
}
