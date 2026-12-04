using System;
using Top.Client.Messages;
using Top.Client.Messages.Guild.Data;
using Top.Client.Messages.Guild.Events;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildMemberPermissionDecoder
    {
        public static IServerEvent Decode(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var permission = GuildMemberPermission.Read(packet);

            return new GuildMemberPermissionChangedEvent(permission.CharacterId,
                (GuildPermissions)permission.Permission);
        }
    }
}
