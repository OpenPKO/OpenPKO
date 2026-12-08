using System.Collections.Generic;
using Top.Client.Messages.Stall.Data;

namespace Top.Client.Messages.Stall.Events
{
    public record StallShownEvent(uint SellerId, string Name, IReadOnlyList<StallItem> Items) : IServerEvent;
}
