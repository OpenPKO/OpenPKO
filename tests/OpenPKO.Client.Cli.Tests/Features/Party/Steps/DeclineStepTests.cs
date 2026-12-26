using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Party.Steps;

public class DeclineStepTests : ScenarioTest
{
    [Test]
    public void Decline_answers_the_open_party_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1")]);

        var exitCode = Run("play Observer", "decline");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<DeclineInviteCommand>().Single().InviterId, Is.EqualTo(7));
    }

    [Test]
    public void Decline_answers_no_to_the_open_fight_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero),
            new FightInvitedEvent([new FightMember("GM1", 45, "Champion", 0, 0)],
                [new FightMember("Observer", 40, "Herbalist", 0, 0)]),
        ]);

        var exitCode = Run("play Observer", "decline");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<FightAnswerCommand>().Single(), Is.EqualTo(new FightAnswerCommand(false)));
        Assert.That(Output.ToString(), Does.Contain("line 2: decline: done, declined the fight invite of GM1"));
    }

    [Test]
    public void Decline_of_a_trade_request_sends_nothing()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), Appear(52, "Anne"),
            new TradeRequestedEvent(TradeKind.Character, 52),
        ]);

        var exitCode = Run("play Observer", "decline");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<AcceptTradeCommand>(), Is.Empty);
        Assert.That(Output.ToString(), Does.Contain("line 2: decline: done, declined the trade request of Anne"));
    }
}
