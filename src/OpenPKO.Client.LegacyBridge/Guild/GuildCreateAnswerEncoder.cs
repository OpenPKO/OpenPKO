using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class GuildCreateAnswerEncoder
    {
        public static void EncodeCreate(CreateGuildCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildCreateAnswerRequest(true, command.GuildName, command.Password).Write(packet);
        }

        public static void EncodeCancel(CancelGuildCreateCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildCreateAnswerRequest(false, string.Empty, string.Empty).Write(packet);
        }
    }
}
