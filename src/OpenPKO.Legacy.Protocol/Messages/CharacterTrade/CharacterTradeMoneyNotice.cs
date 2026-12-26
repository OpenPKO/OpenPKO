using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeMoneyNotice
    {
        public const ushort SubCommand = 819;

        public CharacterTradeMoneyNotice(uint characterId, uint amount, byte currency)
        {
            CharacterId = characterId;
            Amount = amount;
            Currency = currency;
        }

        public uint CharacterId { get; }

        public uint Amount { get; }

        public byte Currency { get; }

        public static CharacterTradeMoneyNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade money notice");

            var characterId = packet.ReadUInt();
            var amount = packet.ReadUInt();

            return new CharacterTradeMoneyNotice(characterId, amount, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteUInt(CharacterId);
            packet.WriteUInt(Amount);
            packet.WriteByte(Currency);
        }
    }
}
