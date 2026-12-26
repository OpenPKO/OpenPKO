using System;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Legacy.Protocol.Messages.Boats;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Ships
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
