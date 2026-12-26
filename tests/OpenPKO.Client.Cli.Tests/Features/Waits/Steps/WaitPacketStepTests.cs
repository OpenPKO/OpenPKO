using System;
using System.Numerics;
using NUnit.Framework;
using OpenPKO.Client.LegacyBridge;
using OpenPKO.Client.Messages.Play.Commands;

namespace OpenPKO.Client.Cli.Tests.Features.Waits.Steps;

public class WaitPacketStepTests : ScenarioTest
{
    [Test]
    public void Wait_packet_shows_the_bytes_of_the_packet()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Packets.Observe(Incoming(5031, 0x00, 0x00, 0x00, 0x10, 0x00, 0x00, 0x00, 0x21));

            return [CreateEnteredMap("Observer", Vector2.Zero)];
        });

        var exitCode = Run("play Observer", "wait-packet 5031 1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.Success), Output.ToString());
        Assert.That(Output.ToString(),
            Does.Contain("line 2: wait-packet 5031 1: done, packet 5031 arrived: 0000001000000021"));
    }

    [Test]
    public void Wait_packet_takes_each_packet_only_once()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Packets.Observe(Incoming(912));

            return [CreateEnteredMap("Observer", Vector2.Zero)];
        });

        var exitCode = Run("play Observer", "wait-packet 912 1", "wait-packet 912 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("line 3: wait-packet 912 0.1: failed, no packet 912 in 0.1 s"));
    }

    [Test]
    public void Wait_packet_skips_an_outgoing_packet()
    {
        ReplyToLogIn("Observer");
        Connection.ReplyTo<BeginPlayCommand>(_ =>
        {
            Packets.Observe(new ObservedPacket(DateTime.Now, PacketDirection.Outgoing, 413, Array.Empty<byte>(), [],
                null));

            return [CreateEnteredMap("Observer", Vector2.Zero)];
        });

        var exitCode = Run("play Observer", "wait-packet 413 0.1");

        Assert.That(exitCode, Is.EqualTo(ExitCode.StepFailed));
        Assert.That(Output.ToString(), Does.Contain("failed, no packet 413 in 0.1 s"));
    }

    private static ObservedPacket Incoming(ushort opcode, params byte[] bytes)
    {
        return new ObservedPacket(DateTime.Now, PacketDirection.Incoming, opcode, bytes, [], null);
    }
}
