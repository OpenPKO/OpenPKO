using System.Numerics;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.SceneEvents;

public record SceneEventSpot(uint WorldId, int Handle, Vector2 Position, SceneEventEntry Entry)
{
    public bool IsPortal => Entry.Kind == SceneEventKind.Action;

    public bool IsClickableBy(bool isOnShip)
    {
        return Entry.Kind is SceneEventKind.Action or SceneEventKind.Entity
               && Entry.Trigger == SceneEventTrigger.Click
               && Entry.IsUsableBy(isOnShip);
    }
}
