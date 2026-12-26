using System;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Combat.Steps;

public class AttackStep(string actorName, TimeSpan timeLimit) : IParsableStep<AttackStep>
{
    private const MoveStates MoveStopFailures = MoveStates.Block | MoveStates.NoTarget | MoveStates.CannotMove;

    public static string Usage => "attack <name> [timeout]";

    public static string Description => "attack the nearest living actor of that name and wait for its death";

    public static AttackStep Parse(StepArguments arguments)
    {
        return new AttackStep(arguments.ReadText(0), arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();
        var worldId = play.RequireCharacter().WorldId;
        var target = session.GetState<SightState>().FindNearestLiving(actorName, play.Position) ??
            throw new StepFailedException($"no living {actorName} is in sight");

        session.Events.RemoveAll(serverEvent => IsStop(serverEvent, worldId));
        session.Send(new CastSkillCommand(worldId, [play.Position, target.Position], play.DefaultSkillId,
            target.WorldId, target.Handle));

        IServerEvent? end = null;

        session.WaitUntil(timeLimit, $"death of {actorName}", () => (end = session.Events.Take(serverEvent =>
            IsDeath(serverEvent, target.WorldId) || IsStop(serverEvent, worldId))) != null);

        if (!IsDeath(end!, target.WorldId))
        {
            throw new StepFailedException(DescribeStop(end!));
        }

        return StepResult.Done($"{actorName} died, the attack ended at {ValueText.FromPoint(play.Position)}");
    }

    private static bool IsDeath(IServerEvent serverEvent, uint targetId)
    {
        return serverEvent is CharacterHitEvent hit && hit.WorldId == targetId && hit.Target.IsDead;
    }

    private static bool IsStop(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent switch
        {
            ActionFailedEvent failed => failed.WorldId == worldId,
            CharacterCastEvent cast => cast.WorldId == worldId && cast.FightState != FightStates.None &&
                (cast.FightState & FightStates.TargetDead) == 0,
            CharacterMovedEvent moved => moved.WorldId == worldId &&
                ((moved.MoveState & MoveStopFailures) != 0 ||
                    ((moved.MoveState & MoveStates.Arrive) != 0 && (moved.MoveState & MoveStates.InRange) == 0)),
            _ => false,
        };
    }

    private static string DescribeStop(IServerEvent serverEvent)
    {
        return serverEvent switch
        {
            ActionFailedEvent failed => $"the server refused the attack ({failed.Reason})",
            CharacterCastEvent cast => $"the fight stopped ({cast.FightState})",
            CharacterMovedEvent moved => $"the walk into range stopped ({moved.MoveState})",
            _ => throw new ArgumentOutOfRangeException(nameof(serverEvent), serverEvent, null),
        };
    }
}
