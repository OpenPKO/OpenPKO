using System;
using Top.Client.Messages.Play.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Play
{
    public static class SetHotbarSlotEncoder
    {
        public static void Encode(SetHotbarSlotCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ShortcutRequest(command.WorldId, packetId, (byte)command.Index, (byte)command.Slot.Type,
                checked((short)command.Slot.GridId)).Write(packet);
        }
    }
}
