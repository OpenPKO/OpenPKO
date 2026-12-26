using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Cli.Features.Combat.Steps;

public class FightStep(FightKind kind, string playerName) : IParsableStep<FightStep>
{
    private const string Duel = "duel";

    private const string Party = "party";

    public static string Usage => "fight <duel|party> <name>";

    public static string Description => "ask the player in sight with that name to a duel or a party fight";

    public static FightStep Parse(StepArguments arguments)
    {
        return arguments.ReadText(0) switch
        {
            Duel => new FightStep(FightKind.Duel, arguments.ReadText(1)),
            Party => new FightStep(FightKind.PartyFight, arguments.ReadText(1)),
            var word => throw new StepFailedException($"'{word}' is not {Duel} or {Party}"),
        };
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();

        play.RequireCharacter();

        var target = session.GetState<SightState>().FindNearestLiving(playerName, play.Position) ??
            throw new StepFailedException($"no living {playerName} is in sight");

        session.Send(new FightAskCommand(kind, target.WorldId, target.Handle));

        return StepResult.Done(kind == FightKind.Duel
            ? $"asked {playerName} to a duel"
            : $"asked {playerName} to a party fight");
    }
}
