using System;
using Top.Client.Messages.Guild.Commands;
using Top.Legacy.Protocol.Messages.Guild;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Guild
{
    public static class VaultGoldEncoder
    {
        public static void EncodeDeposit(DepositVaultGoldCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankGoldRequest(true, command.Gold).Write(packet);
        }

        public static void EncodeWithdrawal(WithdrawVaultGoldCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new GuildBankGoldRequest(false, command.Gold).Write(packet);
        }
    }
}
