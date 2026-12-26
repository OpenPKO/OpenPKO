using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Client.Messages.Trade.Data;
using OpenPKO.Client.Messages.Trade.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Party.Steps;

public class AcceptStepTests : ScenarioTest
{
    [Test]
    public void Accept_answers_yes_to_a_fight_invite_that_came_after_a_party_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1"), InviteToDuel("GM1")]);

        var exitCode = Run("play Observer", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<FightAnswerCommand>().Single(), Is.EqualTo(new FightAnswerCommand(true)));
        Assert.That(Connection.Sent.OfType<AcceptInviteCommand>(), Is.Empty);
        Assert.That(Output.ToString(), Does.Contain("line 2: accept: done, accepted the fight invite of GM1"));
    }

    [Test]
    public void Accept_answers_a_party_invite_that_came_after_a_fight_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), InviteToDuel("GM1"), new PartyInvitedEvent(7, "T1")]);

        var exitCode = Run("play Observer", "accept", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Connection.Sent.OfType<AcceptInviteCommand>().Single().InviterId, Is.EqualTo(7));
        Assert.That(Connection.Sent.OfType<FightAnswerCommand>(), Is.Empty);
        Assert.That(Output.ToString(), Does.Contain("line 3: accept: failed, no invite is open"));
    }

    private static FightInvitedEvent InviteToDuel(string inviterName)
    {
        return new FightInvitedEvent([new FightMember(inviterName, 45, "Champion", 0, 0)],
            [new FightMember("Observer", 40, "Herbalist", 0, 0)]);
    }

    [Test]
    public void Accept_answers_the_open_party_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1")]);

        var exitCode = Run("play Observer", "wait-event PartyInvitedEvent 1", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<AcceptInviteCommand>().Single().InviterId, Is.EqualTo(7));
        Assert.That(Output.ToString(), Does.Contain("line 3: accept: done, accepted the invite of T1"));
    }

    [Test]
    public void Accept_fails_when_the_invite_has_ended()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1"),
            new PartyInviteEndedEvent(7, PartyInviteEndReason.Timeout),
        ]);

        var exitCode = Run("play Observer", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: accept: failed, no invite is open"));
        Assert.That(Connection.Sent.OfType<AcceptInviteCommand>(), Is.Empty);
    }

    [Test]
    public void Wait_event_ignores_the_invite_that_accept_answered()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
            [CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1")]);

        var exitCode = Run("play Observer", "accept", "wait-event PartyInvitedEvent 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 3: wait-event PartyInvitedEvent 0.1: failed, no PartyInvitedEvent in 0.1 s"));
    }

    [Test]
    public void Accept_answers_the_open_trade_request_with_the_id_of_the_requester()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), Appear(52, "Anne"),
            new TradeRequestedEvent(TradeKind.Character, 52),
        ]);

        var exitCode = Run("play Observer", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<AcceptTradeCommand>().Single(),
            Is.EqualTo(new AcceptTradeCommand(TradeKind.Character, 52)));
        Assert.That(Output.ToString(), Does.Contain("line 2: accept: done, accepted the trade request of Anne"));
    }

    [Test]
    public void Accept_answers_a_trade_request_that_came_after_a_party_invite()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        [
            CreateEnteredMap("Observer", Vector2.Zero), new PartyInvitedEvent(7, "T1"),
            new TradeRequestedEvent(TradeKind.Character, 52),
        ]);

        var exitCode = Run("play Observer", "accept");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<AcceptTradeCommand>().Single().RequesterId, Is.EqualTo(52));
        Assert.That(Connection.Sent.OfType<AcceptInviteCommand>(), Is.Empty);
        Assert.That(Output.ToString(), Does.Contain("line 2: accept: done, accepted the trade request of 52"));
    }
}
