using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class ConfirmTradeStep : IParsableStep<ConfirmTradeStep>
{
    public static string Usage => "confirm-trade";

    public static string Description => "confirm the open trade after both sides lock. Does not wait";

    public static ConfirmTradeStep Parse(StepArguments arguments)
    {
        return new ConfirmTradeStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();

        session.Send(session.GetState<TradeState>().Confirm(player.WorldId));

        return StepResult.Done("asked to confirm the trade");
    }
}
