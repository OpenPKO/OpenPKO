using System;
using Top.Legacy.Protocol.Messages.Characters;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Play
{
    public class ItemBeginSee
    {
        public ItemBeginSee(uint worldId, int handle, int itemId, Point position, short angle, short count,
            byte appearType, int sourceId, EntityEvent entityEvent)
        {
            WorldId = worldId;
            Handle = handle;
            ItemId = itemId;
            Position = position;
            Angle = angle;
            Count = count;
            AppearType = appearType;
            SourceId = sourceId;
            Event = entityEvent ?? throw new ArgumentNullException(nameof(entityEvent));
        }

        public uint WorldId { get; }

        public int Handle { get; }

        public int ItemId { get; }

        public Point Position { get; }

        public short Angle { get; }

        public short Count { get; }

        public byte AppearType { get; }

        public int SourceId { get; }

        public EntityEvent Event { get; }

        public static ItemBeginSee Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var handle = packet.ReadInt();
            var itemId = packet.ReadInt();
            var x = packet.ReadInt();
            var y = packet.ReadInt();
            var angle = packet.ReadShort();
            var count = packet.ReadShort();
            var appearType = packet.ReadByte();
            var sourceId = packet.ReadInt();

            return new ItemBeginSee(worldId, handle, itemId, new Point(x, y), angle, count, appearType, sourceId,
                EntityEvent.Read(packet));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteInt(Handle);
            packet.WriteInt(ItemId);
            packet.WriteInt(Position.X);
            packet.WriteInt(Position.Y);
            packet.WriteShort(Angle);
            packet.WriteShort(Count);
            packet.WriteByte(AppearType);
            packet.WriteInt(SourceId);
            Event.Write(packet);
        }
    }
}
