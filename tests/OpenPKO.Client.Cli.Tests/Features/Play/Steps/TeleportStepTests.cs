using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;

namespace OpenPKO.Client.Cli.Tests.Features.Play.Steps;

public class TeleportStepTests : ScenarioTest
{
    [Test]
    public void Teleport_sends_the_gm_move_and_waits_until_the_new_map_is_entered()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SendLocalMessageCommand>(_ => [EnterMagicSea(new Vector2(1200f, 650f))]);

        var exitCode = Run("play Observer", "teleport 1200 650 magicsea");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<SendLocalMessageCommand>().Single().Text, Is.EqualTo("&move 1200,650,magicsea"));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: teleport 1200 650 magicsea: done, entered magicsea at (1200, 650)"));
    }

    [Test]
    public void A_move_after_a_teleport_starts_at_the_new_position()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SendLocalMessageCommand>(_ => [EnterMagicSea(new Vector2(1200f, 650f))]);
        Connection.ReplyTo<MoveCommand>(command =>
            [new CharacterMovedEvent(PlayerId, [command.Path[^1]], MoveStates.Arrive, null)]);

        var exitCode = Run("play Observer", "teleport 1200 650 magicsea", "move 1205 650");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Connection.Sent.OfType<MoveCommand>().Single().Path[0], Is.EqualTo(new Vector2(1200f, 650f)));
    }

    [Test]
    public void A_teleport_the_server_refuses_fails_with_its_code()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<SendLocalMessageCommand>(_ => [new BeginPlayFailedEvent(ServerErrorCode.Unknown)]);

        var exitCode = Run("play Observer", "teleport 1200 650 nowhere");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: teleport 1200 650 nowhere: failed, the server refused the teleport with code Unknown"));
    }

    [Test]
    public void Teleport_fails_at_its_time_limit_when_no_map_is_entered()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "teleport 1200 650 magicsea 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("line 2: teleport 1200 650 magicsea 0.1: failed, no map entry in 0.1 s"));
    }

    [Test]
    public void Teleport_to_a_point_with_a_fraction_of_a_meter_fails_because_the_server_reads_whole_meters()
    {
        ReplyToLogIn("Observer");

        var exitCode = Run("play Observer", "teleport 1200.5 650 magicsea");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, '1200.5' is not a whole number of meters"));
        Assert.That(Connection.Sent.OfType<SendLocalMessageCommand>(), Is.Empty);
    }

    [Test]
    public void Teleport_before_play_fails()
    {
        var exitCode = Run("teleport 1200 650 magicsea");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(),
            Does.Contain("failed, no character is in the world, use play first"));
        Assert.That(Connection.Sent.OfType<SendLocalMessageCommand>(), Is.Empty);
    }

    private static MapEnteredEvent EnterMagicSea(Vector2 position)
    {
        var entered = CreateEnteredMap("Observer", position);

        return new MapEnteredEvent("magicsea", EnterType.Carry, entered.Character, new BagSync(null, []),
            isBagLocked: false, [], [], entered.Character.WorldId);
    }
}
