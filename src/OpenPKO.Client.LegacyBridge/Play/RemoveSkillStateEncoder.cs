using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class RemoveSkillStateEncoder
    {
        public static void Encode(RemoveSkillStateCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new StopStateRequest(command.WorldId, packetId, checked((short)command.StateId)).Write(packet);
        }
    }
}
