using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Play;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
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
