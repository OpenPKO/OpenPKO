using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeSaleRequest
    {
        public const ushort SubCommand = 309;

        public const byte TradeType = 0;

        public TradeSaleRequest(uint npcId, byte bagSlot, byte count)
        {
            NpcId = npcId;
            BagSlot = bagSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public byte BagSlot { get; }

        public byte Count { get; }

        public static TradeSaleRequest Read(PacketReader packet)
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
                    $"A sale carries sub-command {SubCommand} and trade type {TradeType}, and this " +
                    $"one carries {subCommand} and {tradeType}.");
            }

            var bagSlot = packet.ReadByte();

            return new TradeSaleRequest(npcId, bagSlot, packet.ReadByte());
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
            packet.WriteByte(BagSlot);
            packet.WriteByte(Count);
        }
    }
}
