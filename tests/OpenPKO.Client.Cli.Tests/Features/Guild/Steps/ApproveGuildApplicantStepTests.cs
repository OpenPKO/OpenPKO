using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Guild.Steps;

public class ApproveGuildApplicantStepTests : GuildStepTest
{
    private static readonly GuildSummary Summary = new(1, "Test", "Yarr", "Observer", 80, 1, 0);

    [Test]
    public void Guild_approve_asks_for_the_applicants_and_approves_the_named_one()
    {
        EnterWorldWith();
        Connection.ReplyTo<ListGuildApplicantsCommand>(_ =>
            [new GuildDetailsReceivedEvent(Summary, [new GuildApplicant(MemberId, "T1", "Newbie", 40)])]);

        var exitCode = Run("play Observer", "guild-approve T1 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<ApproveGuildApplicantCommand>().Single().CharacterId,
            Is.EqualTo(MemberId));
        Assert.That(Output.ToString(), Does.Contain("line 2: guild-approve T1 1: done, approved T1"));
    }

    [Test]
    public void Guild_approve_fails_when_no_applicant_has_the_name()
    {
        EnterWorldWith();
        Connection.ReplyTo<ListGuildApplicantsCommand>(_ =>
            [new GuildDetailsReceivedEvent(Summary, [new GuildApplicant(17, "T2", "Newbie", 40)])]);

        var exitCode = Run("play Observer", "guild-approve T1 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: guild-approve T1 1: failed, the guild has no applicant named T1, only: T2"));
        Assert.That(Connection.Sent.OfType<ApproveGuildApplicantCommand>(), Is.Empty);
    }

    [Test]
    public void Guild_approve_fails_with_no_applicant_list_at_its_time_limit()
    {
        EnterWorldWith();

        var exitCode = Run("play Observer", "guild-approve T1 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no GuildDetailsReceivedEvent in 0.1 s"));
    }
}
