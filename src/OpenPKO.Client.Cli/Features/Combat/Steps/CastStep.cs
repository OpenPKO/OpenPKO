using System;
using System.Numerics;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Features.Combat.Steps;

public class CastStep(int skillId, string target, Vector2? groundPoint, TimeSpan timeLimit) : IParsableStep<CastStep>
{
    private const string SelfTarget = "self";

    private const MoveStates MoveStopFailures = MoveStates.Block | MoveStates.NoTarget | MoveStates.CannotMove;

    public static string Usage => "cast <skill id> <character name | self | x,y> [timeout]";

    public static string Description => "cast the skill on the nearest living monster, resource or building, on self " +
        "or on a ground point and wait for its skill source";

    public static CastStep Parse(StepArguments arguments)
    {
        return new CastStep(arguments.ReadSkillId(0), arguments.ReadText(1), arguments.FindPoint(1),
            arguments.ReadTimeLimit(2));
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();
        var character = play.RequireCharacter();
        var command = CreateCommand(session, play, character);

        session.Events.RemoveAll(serverEvent => IsEnd(serverEvent, character.WorldId));
        session.Send(command);

        IServerEvent? end = null;

        session.WaitUntil(timeLimit, $"skill source of skill {skillId}", () =>
            (end = session.Events.Take(serverEvent => IsEnd(serverEvent, character.WorldId))) != null);

        return end switch
        {
            CharacterCastEvent cast => StepResult.Done($"skill {skillId} cast, fight state {cast.FightState}"),
            ActionFailedEvent failed => throw new StepFailedException(
                $"the server refused the cast ({failed.Reason})"),
            CharacterMovedEvent moved => throw new StepFailedException(
                $"the walk into attack range stopped ({moved.MoveState})"),
            _ => throw new InvalidOperationException($"the cast wait ended with {end}"),
        };
    }

    private IServerCommand CreateCommand(ScenarioSession session, PlayState play, CharacterState character)
    {
        if (target == SelfTarget)
        {
            return new CastSkillCommand(character.WorldId, [play.Position, play.Position], skillId,
                character.WorldId, character.Handle);
        }

        if (groundPoint is { } point)
        {
            return new CastSkillOnGroundCommand(character.WorldId, [play.Position, point], skillId, point);
        }

        var monster = session.GetState<SightState>().FindNearestLiving(target, play.Position) ??
            throw new StepFailedException($"no living {target} is in sight");

        return new CastSkillCommand(character.WorldId, [play.Position, monster.Position], skillId, monster.WorldId,
            monster.Handle);
    }

    private bool IsEnd(IServerEvent serverEvent, uint worldId)
    {
        return serverEvent switch
        {
            ActionFailedEvent failed => failed.WorldId == worldId,
            CharacterCastEvent cast => cast.WorldId == worldId && cast.SkillId == skillId,
            CharacterMovedEvent moved => moved.WorldId == worldId &&
                ((moved.MoveState & MoveStopFailures) != 0 ||
                    ((moved.MoveState & MoveStates.Arrive) != 0 && (moved.MoveState & MoveStates.InRange) == 0)),
            _ => false,
        };
    }
}
