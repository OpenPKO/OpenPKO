using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Account
{
    public class CreateCharacterRequest
    {
        public CreateCharacterRequest(string characterName, string birthplace, int typeId, int hairId, int faceId)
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

        public static CreateCharacterRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var characterName = packet.ReadString();
            var birthplace = packet.ReadString();
            var typeId = packet.ReadInt();
            var hairId = packet.ReadInt();

            return new CreateCharacterRequest(characterName, birthplace, typeId, hairId, packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(CharacterName);
            packet.WriteString(Birthplace);
            packet.WriteInt(TypeId);
            packet.WriteInt(HairId);
            packet.WriteInt(FaceId);
        }
    }
}
