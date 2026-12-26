using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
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
