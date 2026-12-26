using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionNeed
    {
        public const byte Item = 0;
        public const byte Kill = 1;
        public const byte Description = 5;

        private MissionNeed(byte type, ushort id, ushort count, byte currentCount, string text)
        {
            Type = type;
            Id = id;
            Count = count;
            CurrentCount = currentCount;
            Text = text;
        }

        public byte Type { get; }

        public ushort Id { get; }

        public ushort Count { get; }

        public byte CurrentCount { get; }

        public string Text { get; }

        public static MissionNeed Counted(byte type, ushort id, ushort count, byte currentCount)
        {
            if (type != Item && type != Kill)
            {
                throw new ArgumentException($"A counted need is an item or a kill, and type {type} was given.",
                    nameof(type));
            }

            return new MissionNeed(type, id, count, currentCount, string.Empty);
        }

        public static MissionNeed Described(string text)
        {
            return new MissionNeed(Description, 0, 0, 0, text ?? throw new ArgumentNullException(nameof(text)));
        }

        public static MissionNeed Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadByte();

            switch (type)
            {
                case Item:
                case Kill:
                    var id = packet.ReadUShort();
                    var count = packet.ReadUShort();

                    return Counted(type, id, count, packet.ReadByte());
                case Description:
                    return Described(packet.ReadString());
                default:
                    throw new InvalidDataException(
                        $"A mission need is an item, a kill or a description, and this one has type {type}.");
            }
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(Type);

            if (Type == Description)
            {
                packet.WriteString(Text);

                return;
            }

            packet.WriteUShort(Id);
            packet.WriteUShort(Count);
            packet.WriteByte(CurrentCount);
        }
    }
}
