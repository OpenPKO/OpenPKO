using System.Collections.Generic;
using System.Numerics;

namespace OpenPKO.Client.Messages.Play.Events
{
    public record AreaStatesChangedEvent(Vector2 CellCorner, IReadOnlyList<int> StateIds) : IServerEvent;
}
