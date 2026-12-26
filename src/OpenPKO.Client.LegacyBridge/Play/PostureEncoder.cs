using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
