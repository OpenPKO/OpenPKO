using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class BlackMarketExchangeList
    {
        public BlackMarketExchangeList(uint npcId, IReadOnlyList<BlackTrade> exchanges)
        {
            NpcId = npcId;
            Exchanges = exchanges ?? throw new ArgumentNullException(nameof(exchanges));

            if (exchanges.Count > ushort.MaxValue)
            {
                throw new ArgumentException($"An exchange list has at most {ushort.MaxValue} exchanges.");
            }
        }

        public uint NpcId { get; }

        public IReadOnlyList<BlackTrade> Exchanges { get; }

        public static BlackMarketExchangeList Read(PacketReader packet, bool hasTimeValues)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var npcId = packet.ReadUInt();
            var exchanges = new BlackTrade[packet.ReadUShort()];

            for (var index = 0; index < exchanges.Length; index++)
            {
                var giveItemId = packet.ReadUShort();
                var giveCount = packet.ReadUShort();
                var receiveItemId = packet.ReadUShort();
                var receiveCount = packet.ReadUShort();
                var timeValue = hasTimeValues ? packet.ReadUShort() : (ushort)0;

                exchanges[index] = new BlackTrade(giveItemId, giveCount, receiveItemId, receiveCount,
                    timeValue);
            }

            return new BlackMarketExchangeList(npcId, exchanges);
        }

        public void Write(PacketWriter packet, bool hasTimeValues)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(NpcId);
            packet.WriteUShort((ushort)Exchanges.Count);

            foreach (var exchange in Exchanges)
            {
                packet.WriteUShort(exchange.GiveItemId);
                packet.WriteUShort(exchange.GiveCount);
                packet.WriteUShort(exchange.ReceiveItemId);
                packet.WriteUShort(exchange.ReceiveCount);

                if (hasTimeValues)
                {
                    packet.WriteUShort(exchange.TimeValue);
                }
            }
        }
    }
}
