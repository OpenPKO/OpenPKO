using Top.Client.Cli.Core;
using Top.Client.Cli.Features.Play;
using Top.Client.Cli.Features.Waits;
using Top.Client.Messages.Trade.Commands;
using Top.Client.Messages.Trade.Data;

namespace Top.Client.Cli.Features.Trade.Steps;

public class TradeStep(string playerName) : IParsableStep<TradeStep>
{
    public static string Usage => "trade <name>";

    public static string Description => "ask the player in sight with that name to trade";

    public static TradeStep Parse(StepArguments arguments)
    {
        return new TradeStep(arguments.ReadText(0));
    }

    public StepResult Run(ScenarioSession session)
    {
        var play = session.GetState<PlayState>();

        play.RequireCharacter();

        var target = session.GetState<SightState>().FindNearestLiving(playerName, play.Position) ??
            throw new StepFailedException($"no living {playerName} is in sight");

        session.Send(new RequestTradeCommand(TradeKind.Character, target.WorldId));

        return StepResult.Done($"asked {playerName} to trade");
    }
}
