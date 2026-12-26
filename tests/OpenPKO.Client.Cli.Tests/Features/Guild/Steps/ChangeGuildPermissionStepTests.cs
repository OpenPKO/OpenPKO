using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Guild.Steps;

public class ChangeGuildPermissionStepTests : GuildStepTest
{
    [Test]
    public void Guild_permission_sends_the_bits_and_waits_for_the_reply()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member));
        Connection.ReplyTo<ChangeGuildPermissionCommand>(command =>
            [new GuildMemberPermissionChangedEvent(command.CharacterId, command.Permission)]);

        var exitCode = Run("play Observer", "guild-permission T1 0x21 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<ChangeGuildPermissionCommand>().Single(),
            Is.EqualTo(new ChangeGuildPermissionCommand(MemberId, GuildPermissions.Speak | GuildPermissions.Recruit)));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: guild-permission T1 0x21 1: done, set the permission of T1 to 0x21"));
    }

    [Test]
    public void Guild_permission_reads_decimal_bits()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member));
        Connection.ReplyTo<ChangeGuildPermissionCommand>(command =>
            [new GuildMemberPermissionChangedEvent(command.CharacterId, command.Permission)]);

        var exitCode = Run("play Observer", "guild-permission T1 33 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<ChangeGuildPermissionCommand>().Single().Permission,
            Is.EqualTo((GuildPermissions)33));
    }

    [Test]
    public void Guild_permission_fails_with_no_reply_at_its_time_limit()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member));

        var exitCode = Run("play Observer", "guild-permission T1 0x21 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("failed, no GuildMemberPermissionChangedEvent in 0.1 s"));
    }

    [Test]
    public void Guild_permission_refuses_bits_that_are_not_a_number()
    {
        EnterWorldWith(Listed(LeaderId, Leader, Member));

        var exitCode = Run("play Observer", "guild-permission T1 speak");

        Assert.That(exitCode, Is.Not.EqualTo(ExitCode.Success));
        Assert.That(Output.ToString(), Does.Contain("'speak' is not a bit field such as 33 or 0x21"));
        Assert.That(Connection.Sent.OfType<ChangeGuildPermissionCommand>(), Is.Empty);
    }
}
