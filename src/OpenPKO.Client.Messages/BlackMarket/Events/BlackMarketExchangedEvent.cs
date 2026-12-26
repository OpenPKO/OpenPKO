using System;
using Top.Client.Messages.BlackMarket.Data;

namespace Top.Client.Messages.BlackMarket.Events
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
