using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradePageItems
    {
        public TradePageItems(byte itemType, IReadOnlyList<ushort> itemIds, IReadOnlyList<TradeGoods> goods = null)
        {
            ItemType = itemType;
            ItemIds = itemIds ?? throw new ArgumentNullException(nameof(itemIds));
            Goods = goods ?? Array.Empty<TradeGoods>();

            if (Goods.Count != 0 && Goods.Count != itemIds.Count)
            {
                throw new ArgumentException(
                    $"A sea trade page has goods data for each item, and {Goods.Count} goods for {itemIds.Count} " +
                    "items were given.");
            }
        }

        public byte ItemType { get; }

        public IReadOnlyList<ushort> ItemIds { get; }

        public IReadOnlyList<TradeGoods> Goods { get; }

        public static TradePageItems Read(PacketReader packet, bool hasGoods)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var itemType = packet.ReadByte();
            var itemIds = new ushort[Math.Min((int)packet.ReadByte(), TradePage.MaximumItemCount)];
            var goods = new TradeGoods[hasGoods ? itemIds.Length : 0];

            for (var item = 0; item < itemIds.Length; item++)
            {
                itemIds[item] = packet.ReadUShort();

                if (hasGoods)
                {
                    var count = packet.ReadUShort();
                    var price = packet.ReadUInt();

                    goods[item] = new TradeGoods(count, price, packet.ReadByte());
                }
            }

            return new TradePageItems(itemType, itemIds, goods);
        }

        public void Write(PacketWriter packet, bool hasGoods)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(ItemType);
            packet.WriteByte((byte)ItemIds.Count);

            for (var item = 0; item < ItemIds.Count; item++)
            {
                packet.WriteUShort(ItemIds[item]);

                if (hasGoods)
                {
                    var goods = item < Goods.Count ? Goods[item] : new TradeGoods(0, 0, 0);

                    packet.WriteUShort(goods.Count);
                    packet.WriteUInt(goods.Price);
                    packet.WriteByte(goods.Level);
                }
            }
        }
    }
}
