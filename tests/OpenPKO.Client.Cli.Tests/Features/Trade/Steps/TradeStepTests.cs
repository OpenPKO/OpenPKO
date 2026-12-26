using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;

namespace OpenPKO.Client.Cli.Tests.Features.Trade.Steps;

public class TradeStepTests : ScenarioTest
{
    private const uint AnneId = 52;

    [Test]
    public void Trade_sends_the_trade_request_to_the_player_in_sight()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", new Vector2(2100f, 2780f)), Appear(AnneId, "Anne")]);

        var exitCode = Run("play Observer", "trade Anne");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<RequestTradeCommand>().Single(),
            Is.EqualTo(new RequestTradeCommand(TradeKind.Character, AnneId)));
        Assert.That(Output.ToString(), Does.Contain("line 2: trade Anne: done, asked Anne to trade"));
    }

    [Test]
    public void Trade_fails_when_the_player_is_not_in_sight()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "trade Anne");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: trade Anne: failed, no living Anne is in sight"));
        Assert.That(Connection.Sent.OfType<RequestTradeCommand>(), Is.Empty);
    }
}
