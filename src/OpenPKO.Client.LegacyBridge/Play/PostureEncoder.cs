using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class PostureEncoder
    {
        public static void Encode(PostureCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var posture = command.Posture;

            new LeanRequest(command.WorldId, packetId, posture.Action, posture.Angle,
                MapPointMapper.ToPacketPoint(posture.Position), MapPointMapper.ToWholeCentimeters(posture.Height))
                .Write(packet);
        }
    }
}
