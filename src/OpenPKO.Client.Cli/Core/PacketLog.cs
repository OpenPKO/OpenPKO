using System.Collections.Generic;
using OpenPKO.Client.LegacyBridge;

namespace OpenPKO.Client.Cli.Core;

public class PacketLog : IPacketObserver
{
    private const int MaximumCount = 10_000;

    private readonly List<ObservedPacket> _packets = [];

    private readonly object _lock = new();

    public void Observe(ObservedPacket packet)
    {
        if (packet == null || packet.Direction != PacketDirection.Incoming)
        {
            return;
        }

        lock (_lock)
        {
            _packets.Add(packet);

            if (_packets.Count > MaximumCount)
            {
                _packets.RemoveAt(0);
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _packets.Clear();
        }
    }

    public ObservedPacket? TakeWithOlder(ushort opcode)
    {
        lock (_lock)
        {
            var index = _packets.FindIndex(packet => packet.Opcode == opcode);

            if (index < 0)
            {
                return null;
            }

            var taken = _packets[index];

            _packets.RemoveRange(0, index + 1);

            return taken;
        }
    }
}
