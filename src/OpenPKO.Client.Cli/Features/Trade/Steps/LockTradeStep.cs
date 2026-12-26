using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class LockTradeStep : IParsableStep<LockTradeStep>
{
    public static string Usage => "lock-trade";

    public static string Description => "lock the own side of the open trade. Does not wait";

    public static LockTradeStep Parse(StepArguments arguments)
    {
        return new LockTradeStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();

        session.Send(session.GetState<TradeState>().Lock(player.WorldId));

        return StepResult.Done("asked to lock the trade");
    }
}
