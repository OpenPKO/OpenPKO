using System;
using System.Collections.Generic;

namespace OpenPKO.Client.Messages.SeaTrade.Data
{
    public class SeaTradeItems
    {
        public SeaTradeItems(IReadOnlyList<SeaTradeItem?> sale, IReadOnlyList<SeaTradeItem?> purchase)
        {
            Sale = sale ?? throw new ArgumentNullException(nameof(sale));
            Purchase = purchase ?? throw new ArgumentNullException(nameof(purchase));
        }

        public IReadOnlyList<SeaTradeItem?> Sale { get; }

        public IReadOnlyList<SeaTradeItem?> Purchase { get; }
    }
}
