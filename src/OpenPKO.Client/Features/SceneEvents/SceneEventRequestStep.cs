using System.Numerics;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Features.SceneEvents;

public record SceneEventRequestStep(TriggerSceneEventCommand? Trigger = null, Vector2? WalkTarget = null,
    TriggerEntityEventCommand? EntityTrigger = null, SceneEventSpot? TriggeredSpot = null)
{
    public static readonly SceneEventRequestStep None = new();
}
