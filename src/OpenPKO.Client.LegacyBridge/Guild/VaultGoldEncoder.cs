using System;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Legacy.Protocol.Messages.Guild;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Guild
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
