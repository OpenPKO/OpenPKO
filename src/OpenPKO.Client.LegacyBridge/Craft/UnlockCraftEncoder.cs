using System;
using Top.Client.Messages.Craft.Commands;
using Top.Legacy.Protocol.Messages.Forge;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Craft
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
