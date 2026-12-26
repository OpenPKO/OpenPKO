using System;
using OpenPKO.Client.Cli.Core;
using OpenPKO.Client.LegacyBridge;

namespace OpenPKO.Client.Cli.Features.Waits.Steps;

public class WaitPacketStep(ushort opcode, TimeSpan timeLimit) : IParsableStep<WaitPacketStep>
{
    public static string Usage => "wait-packet <opcode> [timeout]";

    public static string Description => "wait for a server packet by its opcode, such as 5030, and show its bytes";

    public static WaitPacketStep Parse(StepArguments arguments)
    {
        return new WaitPacketStep((ushort)arguments.ReadNumber(0, ushort.MaxValue, "opcode"),
            arguments.ReadTimeLimit(1));
    }

    public StepResult Run(ScenarioSession session)
    {
        var packets = session.GetState<PacketLog>();
        ObservedPacket? arrived = null;

        session.WaitUntil(timeLimit, $"packet {opcode}", () => (arrived = packets.TakeWithOlder(opcode)) != null);

        return StepResult.Done($"packet {opcode} arrived: {Convert.ToHexString(arrived!.Bytes.Span)}");
    }
}
