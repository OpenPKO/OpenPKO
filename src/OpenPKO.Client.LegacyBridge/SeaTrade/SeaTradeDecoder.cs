using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.SeaTrade.Data;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;
using OpenPKO.Logging;

namespace OpenPKO.Client.LegacyBridge.SeaTrade
{
    public static class SeaTradeDecoder
    {
        public static SeaTradeOpenedEvent ToOpened(TradePage page)
        {
            if (page == null)
            {
                throw new ArgumentNullException(nameof(page));
            }

            return new SeaTradeOpenedEvent(page.NpcId, page.Parameter, ToItems(page));
        }

        public static IServerEvent? DecodeAll(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var page = TradePage.Read(packet);

            if (page.TradeType != TradePage.GoodsType)
            {
                Log.Info($"all trade data of NPC {page.NpcId} has trade type {page.TradeType}, not goods, ignored");

                return null;
            }

            return new SeaTradeItemsResetEvent(page.NpcId, ToItems(page));
        }

        public static IServerEvent? DecodeItem(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var data = TradeData.Read(packet);

            if (!Enum.IsDefined(typeof(SeaTradeList), (int)data.Page))
            {
                Log.Info($"trade data of NPC {data.NpcId} is for page {data.Page}, which sea trade does not have, "
                         + "ignored");

                return null;
            }

            return new SeaTradeItemChangedEvent(data.NpcId, (SeaTradeList)data.Page, data.Index, data.ItemId,
                data.Count, checked((int)data.Price));
        }

        private static SeaTradeItems ToItems(TradePage page)
        {
            return new SeaTradeItems(ItemsOf(page, SeaTradeList.Sale), ItemsOf(page, SeaTradeList.Purchase));
        }

        private static IReadOnlyList<SeaTradeItem?> ItemsOf(TradePage page, SeaTradeList list)
        {
            if (page.Pages.FirstOrDefault(items => items.ItemType == (byte)list) is not { } items)
            {
                return [];
            }

            return items.ItemIds
                .Select((itemId, index) => itemId == TradePage.NoItem || index >= items.Goods.Count
                    ? null
                    : new SeaTradeItem(itemId, items.Goods[index].Count, checked((int)items.Goods[index].Price),
                        items.Goods[index].Level))
                .ToArray();
        }
    }
}
