using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Guild.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Guild.Steps;

public class ApplyToGuildStepTests : GuildStepTest
{
    [Test]
    public void Guild_apply_sends_the_guild_id()
    {
        EnterWorldWith();

        var exitCode = Run("play Observer", "guild-apply 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<ApplyToGuildCommand>().Single().GuildId, Is.EqualTo(1));
        Assert.That(Output.ToString(), Does.Contain("line 2: guild-apply 1: done, applied to the guild 1"));
    }
}
