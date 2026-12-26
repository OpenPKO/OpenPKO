using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Guild.Steps;

public class KickGuildMemberStepTests : GuildStepTest
{
    [Test]
    public void Guild_kick_sends_the_character_id_of_the_named_member()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member));

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<KickGuildMemberCommand>().Single().CharacterId, Is.EqualTo(MemberId));
        Assert.That(Output.ToString(), Does.Contain("line 2: guild-kick T1: done, kicked T1 from the guild"));
    }

    [Test]
    public void Guild_kick_finds_a_member_added_after_the_list()
    {
        EnterWorldWith(Listed(LeaderId, Leader), new GuildMemberAddedEvent(Member));

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<KickGuildMemberCommand>().Single().CharacterId, Is.EqualTo(MemberId));
    }

    [Test]
    public void Guild_kick_fails_when_the_character_is_in_no_guild()
    {
        EnterWorldWith();

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: guild-kick T1: failed, the character is in no guild"));
    }

    [Test]
    public void Guild_kick_fails_after_the_guild_stopped()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member), new GuildStoppedEvent());

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 2: guild-kick T1: failed, the character is in no guild"));
    }

    [Test]
    public void Guild_kick_fails_when_the_guild_has_no_member_with_the_name()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member), new GuildMemberRemovedEvent(MemberId));

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: guild-kick T1: failed, the guild has no member named T1, only: Observer"));
        Assert.That(Connection.Sent.OfType<KickGuildMemberCommand>(), Is.Empty);
    }

    [Test]
    public void Guild_kick_fails_on_the_leader()
    {
        EnterWorldWith(Listed(MemberId, Leader, Member));

        var exitCode = Run("play Observer", "guild-kick T1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: guild-kick T1: failed, T1 leads the guild and cannot be kicked"));
        Assert.That(Connection.Sent.OfType<KickGuildMemberCommand>(), Is.Empty);
    }
}
