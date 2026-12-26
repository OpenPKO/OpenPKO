using System;
using System.Collections.Generic;
using System.Linq;
using Top.Client.Messages;
using Top.Client.Messages.BlackMarket.Data;
using Top.Client.Messages.BlackMarket.Events;
using Top.Legacy.Protocol.Messages.Trade;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.BlackMarket
{
    public static class BlackMarketDecoder
    {
        public static IServerEvent DecodeOpened(PacketReader packet)
        {
            var list = BlackMarketExchangeList.Read(packet, true);

            return new BlackMarketOpenedEvent(list.NpcId, ToExchanges(list));
        }

        public static IServerEvent DecodeOpenedWithoutTimeValues(PacketReader packet)
        {
            var list = BlackMarketExchangeList.Read(packet, false);

            return new BlackMarketOpenedEvent(list.NpcId, ToExchanges(list));
        }

        public static IServerEvent DecodeChanged(PacketReader packet)
        {
            var list = BlackMarketExchangeList.Read(packet, true);

            return new BlackMarketExchangesChangedEvent(list.NpcId, ToExchanges(list));
        }

        public static IServerEvent DecodeAnswer(PacketReader packet)
        {
            return BlackMarketExchangeAnswer.Read(packet).Exchange is { } exchange
                ? new BlackMarketExchangedEvent(ToExchange(exchange))
                : new BlackMarketExchangeFailedEvent();
        }

        private static IReadOnlyList<BlackMarketExchange> ToExchanges(BlackMarketExchangeList list)
        {
            return list.Exchanges.Select(ToExchange).ToArray();
        }

        private static BlackMarketExchange ToExchange(BlackTrade trade)
        {
            if (trade == null)
            {
                throw new ArgumentNullException(nameof(trade));
            }

            return new BlackMarketExchange(trade.GiveItemId, trade.GiveCount, trade.ReceiveItemId,
                trade.ReceiveCount, trade.TimeValue);
        }
    }
}
