using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class BankMove
    {
        public const byte BagType = 0;

        public const byte BankType = 1;

        public const short FirstFreeGridId = -1;

        public BankMove(byte sourceType, short sourceGridId, short count, byte targetType, short targetGridId)
        {
            SourceType = sourceType;
            SourceGridId = sourceGridId;
            Count = count;
            TargetType = targetType;
            TargetGridId = targetGridId;
        }

        public byte SourceType { get; }

        public short SourceGridId { get; }

        public short Count { get; }

        public byte TargetType { get; }

        public short TargetGridId { get; }

        public static BankMove Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var sourceType = packet.ReadByte();
            var sourceGridId = packet.ReadShort();
            var count = packet.ReadShort();
            var targetType = packet.ReadByte();

            return new BankMove(sourceType, sourceGridId, count, targetType, packet.ReadShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(SourceType);
            packet.WriteShort(SourceGridId);
            packet.WriteShort(Count);
            packet.WriteByte(TargetType);
            packet.WriteShort(TargetGridId);
        }
    }
}
