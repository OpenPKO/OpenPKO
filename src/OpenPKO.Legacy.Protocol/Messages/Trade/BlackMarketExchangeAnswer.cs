using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Trade
{
    public class BlackMarketExchangeAnswer
    {
        private const byte Done = 1;

        private const byte Failed = 0;

        public BlackMarketExchangeAnswer(BlackTrade exchange)
        {
            Exchange = exchange;
        }

        public bool IsDone => Exchange != null;

        public BlackTrade Exchange { get; }

        public static BlackMarketExchangeAnswer Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.ReadByte() != Done)
            {
                return new BlackMarketExchangeAnswer(null);
            }

            var giveItemId = packet.ReadUShort();
            var giveCount = packet.ReadUShort();
            var receiveItemId = packet.ReadUShort();
            var receiveCount = packet.ReadUShort();

            return new BlackMarketExchangeAnswer(
                new BlackTrade(giveItemId, giveCount, receiveItemId, receiveCount, 0));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (Exchange == null)
            {
                packet.WriteByte(Failed);

                return;
            }

            packet.WriteByte(Done);
            packet.WriteUShort(Exchange.GiveItemId);
            packet.WriteUShort(Exchange.GiveCount);
            packet.WriteUShort(Exchange.ReceiveItemId);
            packet.WriteUShort(Exchange.ReceiveCount);
        }
    }
}
