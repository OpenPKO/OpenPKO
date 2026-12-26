using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class PickUpItemEncoder
    {
        public static void Encode(PickUpItemCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemPickRequest(command.WorldId, packetId, command.ItemWorldId, command.ItemHandle).Write(packet);
        }
    }
}
