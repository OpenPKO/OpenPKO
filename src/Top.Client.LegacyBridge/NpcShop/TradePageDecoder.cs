using System;
using System.Linq;
using Top.Client.LegacyBridge.SeaTrade;
using Top.Client.Messages;
using Top.Client.Messages.NpcShop.Data;
using Top.Client.Messages.NpcShop.Events;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.NpcShop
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
