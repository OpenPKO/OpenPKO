using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeValidateDataNotice
    {
        public const ushort SubCommand = 816;

        public CharacterTradeValidateDataNotice(uint characterId)
        {
            CharacterId = characterId;
        }

        public uint CharacterId { get; }

        public static CharacterTradeValidateDataNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade lock notice");

            return new CharacterTradeValidateDataNotice(packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteUInt(CharacterId);
        }
    }
}
