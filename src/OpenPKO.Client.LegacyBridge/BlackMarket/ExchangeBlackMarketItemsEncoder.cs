using System;
using OpenPKO.Client.Messages.BlackMarket.Commands;
using OpenPKO.Legacy.Protocol.Messages.Trade;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.BlackMarket
{
    public static class ExchangeBlackMarketItemsEncoder
    {
        public static void Encode(ExchangeBlackMarketItemsCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var exchange = command.Exchange;

            new BlackMarketExchangeRequest(command.NpcId, new BlackTrade(checked((ushort)exchange.GiveItemId),
                    checked((ushort)exchange.GiveCount), checked((ushort)exchange.ReceiveItemId),
                    checked((ushort)exchange.ReceiveCount), checked((ushort)exchange.TimeValue)),
                checked((ushort)command.Index)).Write(packet);
        }
    }
}
