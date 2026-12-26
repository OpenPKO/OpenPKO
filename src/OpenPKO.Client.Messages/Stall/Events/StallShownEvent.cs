using System.Collections.Generic;
using OpenPKO.Client.Messages.Stall.Data;

namespace OpenPKO.Client.Messages.Stall.Events
{
    public record StallShownEvent(uint SellerId, string Name, IReadOnlyList<StallItem> Items) : IServerEvent;
}
