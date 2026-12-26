using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class RejectGuildApplicantEncoder
    {
        public static void Encode(RejectGuildApplicantCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildRejectRequest(command.CharacterId).Write(packet);
        }
    }
}
