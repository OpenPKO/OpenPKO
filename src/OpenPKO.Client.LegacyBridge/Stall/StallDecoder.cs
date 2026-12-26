using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.LegacyBridge.Inventory;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Stall.Data;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Contracts;
using OpenPKO.Legacy.Protocol.Messages.Stall;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Stall
{
    public static class StallDecoder
    {
        public static IServerEvent DecodeAllData(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = StallAllDataNotice.Read(packet);

            return new StallShownEvent(notice.SellerId, notice.Name, notice.Goods.Select(ToStallItem).ToArray());
        }

        public static IServerEvent DecodeDeleteGoods(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = StallDeleteGoodsNotice.Read(packet);

            return new StallItemSoldEvent(notice.SellerId, notice.Grid, notice.Count);
        }

        public static IServerEvent DecodeClose(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new StallClosedEvent(StallCloseNotice.Read(packet).SellerId);
        }

        public static IServerEvent DecodeStart(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new StallOpenedEvent(StallStartNotice.Read(packet).SellerId);
        }

        public static IServerEvent DecodeName(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var notice = StallNameNotice.Read(packet);

            return new StallNameChangedEvent(notice.CharacterId, notice.Name);
        }

        private static StallItem ToStallItem(StallGoodsData goods)
        {
            var item = goods.Item != null
                ? BagSyncMapper.ToBagItem(goods.Item)!
                : new BagItem(goods.ItemId, 0, goods.Count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
                    new Dictionary<CharacterStat, float>());

            return new StallItem(goods.Grid, goods.Count, goods.Price, item);
        }
    }
}
