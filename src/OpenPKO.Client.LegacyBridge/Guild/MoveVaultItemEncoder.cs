using System;
using OpenPKO.Client.LegacyBridge.Storage;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
{
    public static class MoveVaultItemEncoder
    {
        public static void Encode(MoveVaultItemCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankMoveRequest(BankMoveMapper.ToBankMove(command.Move)).Write(packet);
        }
    }
}
