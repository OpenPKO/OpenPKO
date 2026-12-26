using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class VaultLogEncoder
    {
        public static void EncodeLogRequest(RequestVaultLogCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankLogRequest(command.WorldId, packetId).Write(packet);
        }

        public static void EncodePageRequest(RequestVaultLogPageCommand command, uint packetId, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankLogPageRequest(command.WorldId, packetId, checked((ushort)command.EntryCount)).Write(packet);
        }
    }
}
