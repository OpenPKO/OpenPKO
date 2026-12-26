using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeItemNotice
    {
        public const ushort SubCommand = 814;

        public const short BoatItemType = 43;

        private CharacterTradeItemNotice(uint characterId, byte operation, short itemId, byte bagSlot, byte tradeSlot,
            byte count, short itemType, ItemGrid item, CharacterTradeBoat boat)
        {
            CharacterId = characterId;
            Operation = operation;
            ItemId = itemId;
            BagSlot = bagSlot;
            TradeSlot = tradeSlot;
            Count = count;
            ItemType = itemType;
            Item = item;
            Boat = boat;
        }

        public uint CharacterId { get; }

        public byte Operation { get; }

        public short ItemId { get; }

        public byte BagSlot { get; }

        public byte TradeSlot { get; }

        public byte Count { get; }

        public short ItemType { get; }

        public ItemGrid Item { get; }

        public CharacterTradeBoat Boat { get; }

        public static CharacterTradeItemNotice ToBag(uint characterId, byte bagSlot, byte tradeSlot, byte count)
        {
            return new CharacterTradeItemNotice(characterId, CharacterTradeOperation.ItemToBag, 0, bagSlot, tradeSlot,
                count, 0, null, null);
        }

        public static CharacterTradeItemNotice ToTrade(uint characterId, byte bagSlot, byte tradeSlot,
            short itemType, ItemGrid item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (itemType == BoatItemType)
            {
                throw new ArgumentException("A boat deed carries the boat data in place of the item data.",
                    nameof(itemType));
            }

            return new CharacterTradeItemNotice(characterId, CharacterTradeOperation.ItemToTrade, item.Id, bagSlot,
                tradeSlot, (byte)item.Count, itemType, item, null);
        }

        public static CharacterTradeItemNotice BoatToTrade(uint characterId, short itemId, byte bagSlot,
            byte tradeSlot, byte count, CharacterTradeBoat boat)
        {
            return new CharacterTradeItemNotice(characterId, CharacterTradeOperation.ItemToTrade, itemId, bagSlot,
                tradeSlot, count, BoatItemType, null, boat);
        }

        public static CharacterTradeItemNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade item notice");

            var characterId = packet.ReadUInt();
            var operation = packet.ReadByte();

            if (operation == CharacterTradeOperation.ItemToBag)
            {
                var removedBagSlot = packet.ReadByte();
                var removedTradeSlot = packet.ReadByte();

                return ToBag(characterId, removedBagSlot, removedTradeSlot, packet.ReadByte());
            }

            if (operation != CharacterTradeOperation.ItemToTrade)
            {
                throw new InvalidDataException($"A trade item notice carries operation {operation}.");
            }

            var itemId = packet.ReadShort();
            var bagSlot = packet.ReadByte();
            var tradeSlot = packet.ReadByte();
            var count = packet.ReadByte();
            var itemType = packet.ReadShort();

            if (itemType == BoatItemType)
            {
                return BoatToTrade(characterId, itemId, bagSlot, tradeSlot, count,
                    packet.ReadByte() == 0 ? null : CharacterTradeBoat.Read(packet));
            }

            return ToTrade(characterId, bagSlot, tradeSlot, itemType, ItemGrid.ReadTradeContent(packet, itemId, count));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteUInt(CharacterId);
            packet.WriteByte(Operation);

            if (Operation == CharacterTradeOperation.ItemToBag)
            {
                packet.WriteByte(BagSlot);
                packet.WriteByte(TradeSlot);
                packet.WriteByte(Count);

                return;
            }

            packet.WriteShort(ItemId);
            packet.WriteByte(BagSlot);
            packet.WriteByte(TradeSlot);
            packet.WriteByte(Count);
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
