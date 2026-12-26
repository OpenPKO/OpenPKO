using System;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Play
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
