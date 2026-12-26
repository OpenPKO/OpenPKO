using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
