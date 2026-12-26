using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.CharacterTrade
{
    public class CharacterTradeResultNotice
    {
        public const ushort SubCommand = 818;

        public const byte Success = 7;

        public const byte Failure = 8;

        public CharacterTradeResultNotice(byte result)
        {
            Result = result;
        }

        public byte Result { get; }

        public bool IsSuccess => Result == Success;

        public static CharacterTradeResultNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            CharacterTradeSubCommand.Expect(packet, SubCommand, "trade result notice");

            return new CharacterTradeResultNotice(packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUShort(SubCommand);
            packet.WriteByte(Result);
        }
    }
}
