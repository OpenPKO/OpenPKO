using System;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Legacy.Protocol.Messages.Account;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Account
{
    public static class CreateCharacterEncoder
    {
        public static void Encode(CreateCharacterCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new CreateCharacterRequest(command.CharacterName, command.Birthplace, command.TypeId, command.HairId,
                command.FaceId).Write(packet);
        }
    }
}
