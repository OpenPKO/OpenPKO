using System;
using System.Linq;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class MoveEncoder
    {
        public static void Encode(MoveCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var path = command.Path.Select(MapPointMapper.ToPacketPoint).ToArray();

            new MoveRequest(command.WorldId, packetId, path).Write(packet);
        }
    }
}
