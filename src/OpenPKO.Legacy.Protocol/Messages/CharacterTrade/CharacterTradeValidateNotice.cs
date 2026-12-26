using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeValidateNotice
    {
        public const ushort SubCommand = 817;

        public CharacterTradeValidateNotice(uint characterId)
        {
            CharacterId = characterId;
        }

        public uint CharacterId { get; }

        public static CharacterTradeValidateNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade confirm notice");

            return new CharacterTradeValidateNotice(packet.ReadUInt());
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
