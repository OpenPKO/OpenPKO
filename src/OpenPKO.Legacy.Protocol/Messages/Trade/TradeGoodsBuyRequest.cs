using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeGoodsBuyRequest
    {
        public const ushort SubCommand = 309;

        public const byte TradeType = 3;

        public TradeGoodsBuyRequest(uint npcId, uint boatId, byte page, byte index, byte cargoSlot, byte count)
        {
            NpcId = npcId;
            BoatId = boatId;
            Page = page;
            Index = index;
            CargoSlot = cargoSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public uint BoatId { get; }

        public byte Page { get; }

        public byte Index { get; }

        public byte CargoSlot { get; }

        public byte Count { get; }

        public static TradeGoodsBuyRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();
            var tradeType = packet.ReadByte();

            if (subCommand != SubCommand || tradeType != TradeType)
            {
                throw new InvalidDataException(
                    $"A goods buy carries sub-command {SubCommand} and trade type {TradeType}, and this one " +
                    $"carries {subCommand} and {tradeType}.");
            }

            var boatId = packet.ReadUInt();
            var page = packet.ReadByte();
            var index = packet.ReadByte();
            var cargoSlot = packet.ReadByte();

            return new TradeGoodsBuyRequest(npcId, boatId, page, index, cargoSlot, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteByte(TradeType);
            packet.WriteUInt(BoatId);
            packet.WriteByte(Page);
            packet.WriteByte(Index);
            packet.WriteByte(CargoSlot);
            packet.WriteByte(Count);
        }
    }
}
