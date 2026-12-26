using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Play.Steps;

public class StopStepTests : ScenarioTest
{
    [Test]
    public void Stop_sends_one_stop_and_waits_for_nothing()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "stop");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<StopMoveCommand>().Count(), Is.EqualTo(1));
        Assert.That(Output.ToString(), Does.Contain("line 2: stop: done, the stop is sent"));
    }

    [Test]
    public void Stop_fails_when_no_character_is_in_the_world()
    {
        var exitCode = Run("stop");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 1: stop: failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<StopMoveCommand>(), Is.Empty);
    }
}
