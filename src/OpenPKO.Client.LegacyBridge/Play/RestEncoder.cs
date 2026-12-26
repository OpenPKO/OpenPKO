using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
