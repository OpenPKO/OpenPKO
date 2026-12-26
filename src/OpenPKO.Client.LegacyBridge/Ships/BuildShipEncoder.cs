using System;
using Top.Client.Messages.Ships.Commands;
using Top.Legacy.Protocol.Messages.Boats;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Ships
{
    public static class BuildShipEncoder
    {
        public static void Encode(BuildShipCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new BoatCreateRequest(command.Name, checked((sbyte)command.BowIndex), checked((sbyte)command.EngineIndex),
                checked((sbyte)command.CannonIndex), checked((sbyte)command.ComponentIndex)).Write(packet);
        }
    }
}
