using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class PutTradeItemStep(int bagSlot, int tradeSlot, int count) : IParsableStep<PutTradeItemStep>
{
    public static string Usage => "trade-put <bag slot> <trade slot> <count>";

    public static string Description => "put the count of the bag item in the slot of the open trade. Does not wait";

    public static PutTradeItemStep Parse(StepArguments arguments)
    {
        return new PutTradeItemStep(arguments.ReadBagSlot(0), arguments.ReadNumber(1, byte.MaxValue, "trade slot"),
            arguments.ReadNumber(2, byte.MaxValue, "count"));
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();

        session.Send(session.GetState<TradeState>().Put(player.WorldId, tradeSlot, bagSlot, count));

        return StepResult.Done($"asked to put {count} of bag slot {bagSlot} in trade slot {tradeSlot}");
    }
}
