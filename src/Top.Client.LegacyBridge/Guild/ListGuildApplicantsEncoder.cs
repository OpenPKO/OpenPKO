using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class ListGuildApplicantsEncoder
    {
        public static void Encode(ListGuildApplicantsCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildApplicantsRequest().Write(packet);
        }
    }
}
