using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class RestEncoder
    {
        public static void Encode(RestCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new SkillPoseRequest(command.WorldId, packetId, checked((short)command.Angle),
                RestPoseMapper.ToPose(command.IsResting)).Write(packet);
        }
    }
}
