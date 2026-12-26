using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
