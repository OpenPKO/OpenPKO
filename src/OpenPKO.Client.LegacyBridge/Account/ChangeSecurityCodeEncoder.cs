using System;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class ChangeSecurityCodeEncoder
    {
        public static void Encode(ChangeSecurityCodeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new ChangeSecondPasswordRequest(command.CurrentCode, command.NewCode).Write(packet);
        }
    }
}
