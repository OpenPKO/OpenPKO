using System;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class CreateSecurityCodeEncoder
    {
        public static void Encode(CreateSecurityCodeCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CreateSecondPasswordRequest(command.Code).Write(packet);
        }
    }
}
