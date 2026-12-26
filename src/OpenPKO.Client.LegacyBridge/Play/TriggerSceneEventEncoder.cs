using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
{
    public static class TriggerSceneEventEncoder
    {
        public static void Encode(TriggerSceneEventCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new EventRequest(command.WorldId, packetId, command.TargetId, command.TargetHandle,
                checked((ushort)command.SceneEventId)).Write(packet);
        }
    }
}
