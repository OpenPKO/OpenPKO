using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class BlackMarketExchangeRequest
    {
        public const ushort SubCommand = 51;

        public BlackMarketExchangeRequest(uint npcId, BlackTrade exchange, ushort index)
        {
            NpcId = npcId;
            Exchange = exchange ?? throw new ArgumentNullException(nameof(exchange));
            Index = index;
        }

        public uint NpcId { get; }

        public BlackTrade Exchange { get; }

        public ushort Index { get; }

        public static BlackMarketExchangeRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var subCommand = packet.ReadUShort();

            if (subCommand != SubCommand)
            {
                throw new InvalidDataException(
                    $"An exchange request carries sub-command {SubCommand}, and this one carries {subCommand}.");
            }

            var timeValue = packet.ReadUShort();
            var giveItemId = packet.ReadUShort();
            var giveCount = packet.ReadUShort();
            var receiveItemId = packet.ReadUShort();
            var receiveCount = packet.ReadUShort();
            var exchange = new BlackTrade(giveItemId, giveCount, receiveItemId, receiveCount, timeValue);

            return new BlackMarketExchangeRequest(npcId, exchange, packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort(SubCommand);
            packet.WriteUShort(Exchange.TimeValue);
            packet.WriteUShort(Exchange.GiveItemId);
            packet.WriteUShort(Exchange.GiveCount);
            packet.WriteUShort(Exchange.ReceiveItemId);
            packet.WriteUShort(Exchange.ReceiveCount);
            packet.WriteUShort(Index);
        }
    }
}
