using System.Numerics;
using Top.Client.Messages.Play.Commands;

namespace Top.Client.Features.SceneEvents;

public record SceneEventRequestStep(TriggerSceneEventCommand? Trigger = null, Vector2? WalkTarget = null)
{
    public static readonly SceneEventRequestStep None = new();
}
