using System;
using System.Collections.Generic;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Combat.Steps;

public class GatherStep(string resourceName, TimeSpan timeLimit) : IParsableStep<GatherStep>
{
    private static readonly Dictionary<CharacterControlType, int> SkillIdsByResource = new()
    {
        [CharacterControlType.MonsterTree] = 200,
        [CharacterControlType.MonsterMine] = 201,
        [CharacterControlType.MonsterFish] = 231,
        [CharacterControlType.MonsterDeadShip] = 232,
    };

    public static string Usage => "gather <resource name> [timeout]";

    public static string Description => "gather from the nearest living resource of that name until the gather stops";

    public static GatherStep Parse(StepArguments arguments)
    {
        return new GatherStep(arguments.ReadText(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();
        var worldId = play.RequireCharacter().WorldId;

        if (session.GetState<SightState>().FindNearestLiving(resourceName, play.Position) is not { } resource
            || !SkillIdsByResource.TryGetValue(resource.ControlType, out var skillId))
        {
            throw new StepFailedException($"no living resource {resourceName} is in sight");
        }

        var progress = new GatherProgress(resource.Hp, 0, null);

        session.Events.RemoveAll(serverEvent => IsGatherEvent(serverEvent, worldId, resource.WorldId));
        session.Send(new CastSkillCommand(worldId, [play.Position, resource.Position], skillId, resource.WorldId,
            resource.Handle));

        session.WaitUntil(timeLimit, $"end of the gather on {resourceName}", () =>
        {
            while (progress.Stop == null
                   && session.Events.Take(serverEvent => IsGatherEvent(serverEvent, worldId, resource.WorldId)) is
                       { } next)
            {
                progress = ApplyEvent(progress, next);
            }

            return progress.Stop != null;
        });

        if (progress.Stop!.SendsStop)
        {
            session.Send(new StopMoveCommand());
        }

        return StepResult.Done($"{progress.Stop.Reason}, HP {progress.Hp} after {progress.HitCount} hits");
    }

    private GatherProgress ApplyEvent(GatherProgress progress, IServerEvent serverEvent)
    {
        switch (serverEvent)
        {
            case CharacterHitEvent hit:
                var hitCount = progress.HitCount + 1;

                if (hit.Target.Attributes.Hp is not { } newHp)
                {
                    return progress with
                    {
                        HitCount = hitCount, Stop = new GatherStop("a hit did not change the HP", SendsStop: true),
                    };
                }

                return new GatherProgress(newHp, hitCount,
                    hit.Target.IsDead ? new GatherStop($"{resourceName} died", SendsStop: false) : null);
            case ActionFailedEvent failed:
                return progress with
                {
                    Stop = new GatherStop($"the server refused the cast ({failed.Reason})", SendsStop: false),
                };
            case CharacterCastEvent cast when cast.FightState != FightStates.None:
                return progress with
                {
                    Stop = new GatherStop($"the fight stopped ({cast.FightState})", SendsStop: false),
                };
            default:
                return progress;
        }
    }

    private static bool IsGatherEvent(IServerEvent serverEvent, uint worldId, uint resourceId)
    {
        return serverEvent switch
        {
            CharacterHitEvent hit => hit.WorldId == resourceId && hit.SourceId == worldId,
            ActionFailedEvent failed => failed.WorldId == worldId,
            CharacterCastEvent cast => cast.WorldId == worldId,
            _ => false,
        };
    }

    private record GatherStop(string Reason, bool SendsStop);

    private record GatherProgress(int Hp, int HitCount, GatherStop? Stop);
}
