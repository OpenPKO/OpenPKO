using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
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
