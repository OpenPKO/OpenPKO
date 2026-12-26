using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeGoodsSaleRequest
    {
        public const ushort SubCommand = 309;

        public const byte TradeType = 2;

        public TradeGoodsSaleRequest(uint npcId, uint boatId, byte cargoSlot, byte count)
        {
            NpcId = npcId;
            BoatId = boatId;
            CargoSlot = cargoSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public uint BoatId { get; }

        public byte CargoSlot { get; }

        public byte Count { get; }

        public static TradeGoodsSaleRequest Read(PacketReader packet)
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
                    $"A goods sale carries sub-command {SubCommand} and trade type {TradeType}, and this one " +
                    $"carries {subCommand} and {tradeType}.");
            }

            var boatId = packet.ReadUInt();
            var cargoSlot = packet.ReadByte();

            return new TradeGoodsSaleRequest(npcId, boatId, cargoSlot, packet.ReadByte());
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
            packet.WriteByte(CargoSlot);
            packet.WriteByte(Count);
        }
    }
}
