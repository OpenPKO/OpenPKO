using System;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class DeleteCharacterEncoder
    {
        public static void Encode(DeleteCharacterCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new DeleteCharacterRequest((byte)command.CharacterIndex, command.Code).Write(packet);
        }
    }
}
