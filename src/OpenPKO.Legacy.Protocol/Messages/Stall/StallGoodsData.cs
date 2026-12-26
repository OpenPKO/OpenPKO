using System;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.CharacterTrade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallGoodsData
    {
        public const short BoatItemType = 43;

        private StallGoodsData(byte grid, short itemId, byte count, uint price, short itemType, ItemGrid item,
            CharacterTradeBoat boat)
        {
            Grid = grid;
            ItemId = itemId;
            Count = count;
            Price = price;
            ItemType = itemType;
            Item = item;
            Boat = boat;
        }

        public byte Grid { get; }

        public short ItemId { get; }

        public byte Count { get; }

        public uint Price { get; }

        public short ItemType { get; }

        public ItemGrid Item { get; }

        public CharacterTradeBoat Boat { get; }

        public static StallGoodsData Goods(byte grid, uint price, short itemType, ItemGrid item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (itemType == BoatItemType)
            {
                throw new ArgumentException("A ship deed carries the boat data in place of the item data.",
                    nameof(itemType));
            }

            return new StallGoodsData(grid, item.Id, (byte)item.Count, price, itemType, item, null);
        }

        public static StallGoodsData BoatDeed(byte grid, short itemId, byte count, uint price, CharacterTradeBoat boat)
        {
            return new StallGoodsData(grid, itemId, count, price, BoatItemType, null, boat);
        }

        public static StallGoodsData Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var grid = packet.ReadByte();
            var itemId = packet.ReadShort();
            var count = packet.ReadByte();
            var price = packet.ReadUInt();
            var itemType = packet.ReadShort();

            if (itemType == BoatItemType)
            {
                return BoatDeed(grid, itemId, count, price,
                    packet.ReadByte() == 0 ? null : CharacterTradeBoat.Read(packet));
            }

            return Goods(grid, price, itemType, ItemGrid.ReadTradeContent(packet, itemId, count));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Grid);
            packet.WriteShort(ItemId);
            packet.WriteByte(Count);
            packet.WriteUInt(Price);
            packet.WriteShort(ItemType);

            if (ItemType != BoatItemType)
            {
                Item.WriteTradeContent(packet);

                return;
            }

            if (Boat == null)
            {
                packet.WriteByte(0);

                return;
            }

            packet.WriteByte(1);
            Boat.Write(packet);
        }
    }
}
