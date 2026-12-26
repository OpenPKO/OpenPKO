using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Trade.Steps;

public class CancelTradeStepTests : ScenarioTest
{
    private const uint AnneId = 52;

    [Test]
    public void Cancel_trade_names_the_requester_when_the_own_character_accepted()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), new TradeStartedEvent(TradeKind.Character, AnneId, PlayerId)]);

        var exitCode = Run("play Observer", "cancel-trade");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<CancelTradeCommand>().Single(),
            Is.EqualTo(new CancelTradeCommand(TradeKind.Character, AnneId)));
        Assert.That(Output.ToString(), Does.Contain("line 2: cancel-trade: done, cancelled the trade with 52"));
    }

    [Test]
    public void Cancel_trade_names_the_acceptor_when_the_own_character_requested()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), Appear(AnneId, "Anne"),
            new TradeStartedEvent(TradeKind.Character, PlayerId, AnneId),
        ]);

        var exitCode = Run("play Observer", "cancel-trade");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<CancelTradeCommand>().Single().PartnerId, Is.EqualTo(AnneId));
        Assert.That(Output.ToString(), Does.Contain("line 2: cancel-trade: done, cancelled the trade with Anne"));
    }

    [Test]
    public void Cancel_trade_fails_when_the_trade_has_closed()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), new TradeStartedEvent(TradeKind.Character, AnneId, PlayerId),
            new TradeCancelledEvent(AnneId),
        ]);

        var exitCode = Run("play Observer", "cancel-trade");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: cancel-trade: failed, no trade is open"));
        Assert.That(Connection.Sent.OfType<CancelTradeCommand>(), Is.Empty);
    }
}
