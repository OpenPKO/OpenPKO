using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
