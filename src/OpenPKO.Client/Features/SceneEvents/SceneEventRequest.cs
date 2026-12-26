using System;
using System.Numerics;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.SceneEvents;

public class SceneEventRequest
{
    private const float TriggerRange = 2f;

    private uint _playerId;

    private uint? _targetId;

    public SceneEventRequestStep Start(uint playerId, SceneEventSpot spot, Vector2 playerPosition, bool isOnShip,
        bool isPlayerMoving)
    {
        _targetId = null;

        if (!spot.IsClickableBy(isOnShip))
        {
            return SceneEventRequestStep.None;
        }

        _playerId = playerId;

        if (!isPlayerMoving && IsInRange(playerPosition, spot))
        {
            return Trigger(spot);
        }

        _targetId = spot.WorldId;

        return new SceneEventRequestStep(WalkTarget: spot.Position);
    }

    public void Cancel()
    {
        _targetId = null;
    }

    public SceneEventRequestStep Update(Vector2 playerPosition, bool isPlayerMoving,
        Func<uint, SceneEventSpot?> findSpot)
    {
        if (_targetId is not { } targetId)
        {
            return SceneEventRequestStep.None;
        }

        if (findSpot(targetId) is not { } spot)
        {
            _targetId = null;

            return SceneEventRequestStep.None;
        }

        if (isPlayerMoving)
        {
            return SceneEventRequestStep.None;
        }

        _targetId = null;

        return IsInRange(playerPosition, spot) ? Trigger(spot) : SceneEventRequestStep.None;
    }

    private static bool IsInRange(Vector2 playerPosition, SceneEventSpot spot)
    {
        return Vector2.Distance(playerPosition, spot.Position) <= TriggerRange;
    }

    private SceneEventRequestStep Trigger(SceneEventSpot spot)
    {
        return spot.Entry.Kind == SceneEventKind.Entity
            ? new SceneEventRequestStep(EntityTrigger: new TriggerEntityEventCommand(spot.WorldId),
                TriggeredSpot: spot)
            : new SceneEventRequestStep(new TriggerSceneEventCommand(_playerId, spot.WorldId, spot.Handle,
                spot.Entry.Id), TriggeredSpot: spot);
    }
}
