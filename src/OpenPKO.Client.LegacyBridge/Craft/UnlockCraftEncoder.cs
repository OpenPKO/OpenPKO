using System;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Legacy.Protocol.Messages.Forge;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Craft
{
    public static class UnlockCraftEncoder
    {
        public static void Encode(UnlockCraftCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ItemForgeCanActionRequest().Write(packet);
        }
    }
}
