using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class ApplyToGuildEncoder
    {
        public static void Encode(ApplyToGuildCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildApplyRequest(command.GuildId).Write(packet);
        }
    }
}
