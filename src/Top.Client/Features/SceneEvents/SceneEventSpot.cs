using System.Numerics;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.SceneEvents;

public record SceneEventSpot(uint WorldId, int Handle, Vector2 Position, SceneEventEntry Entry)
{
    // TODO: Send CMD_CM_ENTITY_EVENT 345 for an entity event, once a feature needs it.
    public bool IsClickableBy(bool isOnBoat)
    {
        return Entry.Kind == SceneEventKind.Action
               && Entry.Trigger == SceneEventTrigger.Click
               && Entry.IsUsableBy(isOnBoat);
    }
}
