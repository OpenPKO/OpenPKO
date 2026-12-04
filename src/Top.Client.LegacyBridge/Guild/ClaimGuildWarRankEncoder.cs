using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class ClaimGuildWarRankEncoder
    {
        public static void Encode(ClaimGuildWarRankCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildRankClaimRequest((byte)command.Rank, command.Bid).Write(packet);
        }
    }
}
