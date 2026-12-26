using System;
using System.Collections.Generic;

namespace OpenPKO.Client.Messages.NpcShop.Data
{
    public class NpcShopPage
    {
        public NpcShopPage(NpcShopPageKind kind, IReadOnlyList<int?> itemIds)
        {
            Kind = kind;
            ItemIds = itemIds ?? throw new ArgumentNullException(nameof(itemIds));
        }

        public NpcShopPageKind Kind { get; }

        public IReadOnlyList<int?> ItemIds { get; }
    }
}
