using System;
using System.Collections.Generic;
using Top.Client.Messages.NpcShop.Data;

namespace Top.Client.Messages.NpcShop.Events
{
    public class NpcShopOpenedEvent : IServerEvent
    {
        public NpcShopOpenedEvent(uint npcId, IReadOnlyList<NpcShopPage> pages)
        {
            NpcId = npcId;
            Pages = pages ?? throw new ArgumentNullException(nameof(pages));
        }

        public uint NpcId { get; }

        public IReadOnlyList<NpcShopPage> Pages { get; }
    }
}
