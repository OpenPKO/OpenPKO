using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class RequestVaultEncoder
    {
        public static void Encode(RequestVaultCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankRequest(command.WorldId, packetId).Write(packet);
        }
    }
}
