using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class GuildApplyConfirmAnswerEncoder
    {
        public static void EncodeConfirm(ConfirmGuildApplicationCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildApplyConfirmAnswerRequest(true).Write(packet);
        }

        public static void EncodeCancel(CancelGuildApplicationCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildApplyConfirmAnswerRequest(false).Write(packet);
        }
    }
}
