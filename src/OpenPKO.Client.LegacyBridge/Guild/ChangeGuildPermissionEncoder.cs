using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class ChangeGuildPermissionEncoder
    {
        public static void Encode(ChangeGuildPermissionCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildPermissionRequest(command.CharacterId, (uint)command.Permission).Write(packet);
        }
    }
}
