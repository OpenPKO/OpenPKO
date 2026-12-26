using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.Cli.Features.Play;
using OpenPKO.Client.Cli.Features.Waits;

namespace OpenPKO.Client.Cli.Features.Trade.Steps;

public class CancelTradeStep : IParsableStep<CancelTradeStep>
{
    public static string Usage => "cancel-trade";

    public static string Description => "cancel the open trade, as Esc does";

    public static CancelTradeStep Parse(StepArguments arguments)
    {
        return new CancelTradeStep();
    }

    public StepResult Run(ScenarioSession session)
    {
        var player = session.GetState<PlayState>().RequireCharacter();
        var cancel = session.GetState<TradeState>().Cancel(player.WorldId);

        session.Send(cancel);

        var partnerName = session.GetState<SightState>().FindName(cancel.PartnerId) ?? cancel.PartnerId.ToString();

        return StepResult.Done($"cancelled the trade with {partnerName}");
    }
}
