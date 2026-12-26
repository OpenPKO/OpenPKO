using System.Collections.Generic;
using System.Numerics;

namespace Top.Client.Messages.Play.Events
{
    public record AreaStatesChangedEvent(Vector2 CellCorner, IReadOnlyList<int> StateIds) : IServerEvent;
}
