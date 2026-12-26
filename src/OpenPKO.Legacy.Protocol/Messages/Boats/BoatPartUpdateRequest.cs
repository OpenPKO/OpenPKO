using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatPartUpdateRequest
    {
        public BoatPartUpdateRequest(sbyte headerIndex, sbyte engineIndex, sbyte cannonIndex, sbyte equipmentIndex)
        {
            HeaderIndex = headerIndex;
            EngineIndex = engineIndex;
            CannonIndex = cannonIndex;
            EquipmentIndex = equipmentIndex;
        }

        public sbyte HeaderIndex { get; }

        public sbyte EngineIndex { get; }

        public sbyte CannonIndex { get; }

        public sbyte EquipmentIndex { get; }

        public static BoatPartUpdateRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var headerIndex = unchecked((sbyte)packet.ReadByte());
            var engineIndex = unchecked((sbyte)packet.ReadByte());
            var cannonIndex = unchecked((sbyte)packet.ReadByte());

            return new BoatPartUpdateRequest(headerIndex, engineIndex, cannonIndex,
                unchecked((sbyte)packet.ReadByte()));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(unchecked((byte)HeaderIndex));
            packet.WriteByte(unchecked((byte)EngineIndex));
            packet.WriteByte(unchecked((byte)CannonIndex));
            packet.WriteByte(unchecked((byte)EquipmentIndex));
        }
    }
}
