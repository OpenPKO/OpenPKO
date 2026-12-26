using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Skills.Steps;

public class StopStateStepTests : ScenarioTest
{
    [Test]
    public void Stop_state_sends_the_state_removal_of_the_own_character()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "stop-state 43");

        var sent = Connection.Sent.OfType<RemoveSkillStateCommand>().Single();
        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(sent.WorldId, Is.EqualTo(PlayerId));
        Assert.That(sent.StateId, Is.EqualTo(43));
        Assert.That(Output.ToString(), Does.Contain("line 2: stop-state 43: done, asked to stop state 43"));
    }

    [Test]
    public void Stop_state_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("stop-state 43");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 1: stop-state 43: failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<RemoveSkillStateCommand>(), Is.Empty);
    }
}
