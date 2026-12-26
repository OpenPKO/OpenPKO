using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class TradeBuyRequest
    {
        public const ushort SubCommand = 309;

        public const byte TradeType = 1;

        public TradeBuyRequest(uint npcId, byte page, byte index, byte bagSlot, byte count)
        {
            NpcId = npcId;
            Page = page;
            Index = index;
            BagSlot = bagSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public byte Page { get; }

        public byte Index { get; }

        public byte BagSlot { get; }

        public byte Count { get; }

        public static TradeBuyRequest Read(PacketReader packet)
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
                    $"A buy carries sub-command {SubCommand} and trade type {TradeType}, and this one carries " +
                    $"{subCommand} and {tradeType}.");
            }

            var page = packet.ReadByte();
            var index = packet.ReadByte();
            var bagSlot = packet.ReadByte();

            return new TradeBuyRequest(npcId, page, index, bagSlot, packet.ReadByte());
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
            packet.WriteByte(Page);
            packet.WriteByte(Index);
            packet.WriteByte(BagSlot);
            packet.WriteByte(Count);
        }
    }
}
