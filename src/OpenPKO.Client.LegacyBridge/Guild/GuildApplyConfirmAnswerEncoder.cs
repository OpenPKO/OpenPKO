using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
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
