using System;
using Top.Client.LegacyBridge.Storage;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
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
