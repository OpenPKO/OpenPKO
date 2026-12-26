using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class TakeTradeItemStep(int tradeSlot) : IParsableStep<TakeTradeItemStep>
{
    public static string Usage => "trade-take <trade slot>";

    public static string Description => "take the own item of the trade slot back to the bag. Does not wait";

    public static TakeTradeItemStep Parse(StepArguments arguments)
    {
        return new TakeTradeItemStep(arguments.ReadNumber(0, byte.MaxValue, "trade slot"));
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();

        session.Send(session.GetState<TradeState>().Take(player.WorldId, tradeSlot));

        return StepResult.Done($"asked to take trade slot {tradeSlot}");
    }
}
