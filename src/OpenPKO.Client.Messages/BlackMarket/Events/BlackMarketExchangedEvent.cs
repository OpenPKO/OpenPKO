using System;
using OpenPKO.Client.Messages.BlackMarket.Data;

namespace OpenPKO.Client.Messages.BlackMarket.Events
{
    public class BlackMarketExchangedEvent : IServerEvent
    {
        public BlackMarketExchangedEvent(BlackMarketExchange exchange)
        {
            Exchange = exchange ?? throw new ArgumentNullException(nameof(exchange));
        }

        public BlackMarketExchange Exchange { get; }
    }
}
