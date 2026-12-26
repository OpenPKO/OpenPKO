using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeAnswerNotice
    {
        private const byte RejectionResult = 0;

        private const int RejectionSize = sizeof(byte) + sizeof(byte);

        public ItemForgeAnswerNotice(uint characterId, byte type, byte result)
            : this((uint?)characterId, type, result)
        {
        }

        private ItemForgeAnswerNotice(uint? characterId, byte type, byte result)
        {
            CharacterId = characterId;
            Type = type;
            Result = result;
        }

        public uint? CharacterId { get; }

        public byte Type { get; }

        public byte Result { get; }

        public static ItemForgeAnswerNotice Rejection(byte type)
        {
            return new ItemForgeAnswerNotice(null, type, RejectionResult);
        }

        public static ItemForgeAnswerNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.Remaining == RejectionSize)
            {
                var rejectedType = packet.ReadByte();

                return new ItemForgeAnswerNotice(null, rejectedType, packet.ReadByte());
            }

            var characterId = packet.ReadUInt();
            var type = packet.ReadByte();

            return new ItemForgeAnswerNotice(characterId, type, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (CharacterId is { } characterId)
            {
                packet.WriteUInt(characterId);
            }

            packet.WriteByte(Type);
            packet.WriteByte(Result);
        }
    }
}
