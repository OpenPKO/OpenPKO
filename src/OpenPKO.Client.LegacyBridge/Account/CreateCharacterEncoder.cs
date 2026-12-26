using System;
using Top.Client.Messages.Account.Commands;
using Top.Legacy.Protocol.Messages.Account;
using Top.Legacy.Protocol.Packets;

namespace Top.Client.LegacyBridge.Account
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
