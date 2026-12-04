using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class ApproveGuildApplicantEncoder
    {
        public static void Encode(ApproveGuildApplicantCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildApproveRequest(command.CharacterId).Write(packet);
        }
    }
}
