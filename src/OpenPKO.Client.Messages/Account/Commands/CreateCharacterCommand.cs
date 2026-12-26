using System;

namespace OpenPKO.Client.Messages.Account.Commands
{
    public class CreateCharacterCommand : IServerCommand
    {
        public CreateCharacterCommand(string characterName, string birthplace, int typeId, int hairId, int faceId)
        {
            CharacterName = characterName ?? throw new ArgumentNullException(nameof(characterName));
            Birthplace = birthplace ?? throw new ArgumentNullException(nameof(birthplace));
            TypeId = typeId;
            HairId = hairId;
            FaceId = faceId;
        }

        public string CharacterName { get; }

        public string Birthplace { get; }

        public int TypeId { get; }

        public int HairId { get; }

        public int FaceId { get; }
    }
}
