using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Chat.Steps;

public class ChannelSayStepTests : ScenarioTest
{
    [Test]
    public void Say_party_sends_the_rest_of_the_line_as_one_party_message()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "say-party   meet at  the gate ");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SendPartyMessageCommand>().Single().Text, Is.EqualTo("meet at  the gate"));
        Assert.That(Output.ToString(), Does.Contain("done, said the line in Party"));
    }

    [Test]
    public void Say_guild_sends_the_rest_of_the_line_as_one_guild_message()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "say-guild hi all");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SendGuildMessageCommand>().Single().Text, Is.EqualTo("hi all"));
    }

    [Test]
    public void Say_world_sends_the_rest_of_the_line_as_one_world_message()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "say-world LF party");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SendWorldMessageCommand>().Single().Text, Is.EqualTo("LF party"));
    }

    [Test]
    public void Say_trade_sends_the_rest_of_the_line_as_one_trade_message()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "say-trade S> Elven Fruit");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SendTradeMessageCommand>().Single().Text, Is.EqualTo("S> Elven Fruit"));
    }

    [Test]
    public void The_private_message_step_sends_the_rest_of_the_line_as_one_private_message_to_the_named_player()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "pm T1  do you still need  the fruit? ");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        var sent = Connection.Sent.OfType<SendPrivateMessageCommand>().Single();
        Assert.That(sent.TargetName, Is.EqualTo("T1"));
        Assert.That(sent.Text, Is.EqualTo("do you still need  the fruit?"));
        Assert.That(Output.ToString(), Does.Contain("done, said the line to T1"));
    }

    [Test]
    public void The_private_message_step_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("pm T1 hi");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Connection.Sent.OfType<SendPrivateMessageCommand>(), Is.Empty);
    }

    [Test]
    public void A_channel_say_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("say-world hi");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<SendWorldMessageCommand>(), Is.Empty);
    }

    [Test]
    public void A_channel_say_right_after_a_say_does_not_wait_for_the_say_interval()
    {
        var stopwatch = Stopwatch.StartNew();
        var sentAt = new List<TimeSpan>();
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SendLocalMessageCommand>(_ => Record(sentAt, stopwatch));
        Connection.ReplyTo<SendPartyMessageCommand>(_ => Record(sentAt, stopwatch));

        var exitCode = Run("play Observer", "say hi", "say-party hi");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(sentAt[1] - sentAt[0], Is.LessThan(SayInterval));
    }

    private static IServerEvent[] Record(List<TimeSpan> sentAt, Stopwatch stopwatch)
    {
        sentAt.Add(stopwatch.Elapsed);

        return [];
    }
}
