using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class SetTradeGoldStep(int gold) : IParsableStep<SetTradeGoldStep>
{
    public static string Usage => "trade-gold <gold>";

    public static string Description => "set the gold of the own side of the open trade. Does not wait";

    public static SetTradeGoldStep Parse(StepArguments arguments)
    {
        return new SetTradeGoldStep(arguments.ReadNumber(0, int.MaxValue, "gold"));
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();

        session.Send(session.GetState<TradeState>().SetGold(player.WorldId, gold));

        return StepResult.Done($"asked to set {gold} gold");
    }
}
