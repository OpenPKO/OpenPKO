using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionPrize
    {
        public const byte Item = 0;
        public const byte Money = 1;
        public const byte Fame = 2;
        public const byte TradeTax = 3;
        public const byte FairyExperience = 4;

        public MissionPrize(byte type, ushort value1, ushort value2)
        {
            Type = type;
            Value1 = value1;
            Value2 = value2;
        }

        public byte Type { get; }

        public ushort Value1 { get; }

        public ushort Value2 { get; }

        public static MissionPrize Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();
            var value1 = packet.ReadUShort();

            return new MissionPrize(type, value1, packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUShort(Value1);
            packet.WriteUShort(Value2);
        }
    }
}
