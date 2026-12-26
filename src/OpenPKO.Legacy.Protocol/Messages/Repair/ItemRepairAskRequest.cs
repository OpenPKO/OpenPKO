using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Repair
{
    public class ItemRepairAskRequest
    {
        public const byte EquipmentPlace = 1;

        public const byte BagPlace = 2;

        public ItemRepairAskRequest(uint worldId, uint handle, byte placeType, byte placeId)
        {
            WorldId = worldId;
            Handle = handle;
            PlaceType = placeType;
            PlaceId = placeId;
        }

        public uint WorldId { get; }

        public uint Handle { get; }

        public byte PlaceType { get; }

        public byte PlaceId { get; }

        public static ItemRepairAskRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var worldId = packet.ReadUInt();
            var handle = packet.ReadUInt();
            var placeType = packet.ReadByte();

            return new ItemRepairAskRequest(worldId, handle, placeType, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(WorldId);
            packet.WriteUInt(Handle);
            packet.WriteByte(PlaceType);
            packet.WriteByte(PlaceId);
        }
    }
}
