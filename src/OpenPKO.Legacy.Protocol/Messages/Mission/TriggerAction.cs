using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class TriggerAction
    {
        public const byte Kill = 2;
        public const byte GetItem = 5;

        public TriggerAction(byte type, ushort id, ushort count, ushort currentCount)
        {
            Type = type;
            Id = id;
            Count = count;
            CurrentCount = currentCount;
        }

        public byte Type { get; }

        public ushort Id { get; }

        public ushort Count { get; }

        public ushort CurrentCount { get; }

        public static TriggerAction Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();
            var id = packet.ReadUShort();
            var count = packet.ReadUShort();

            return new TriggerAction(type, id, count, packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);
            packet.WriteUShort(Id);
            packet.WriteUShort(Count);
            packet.WriteUShort(CurrentCount);
        }
    }
}
