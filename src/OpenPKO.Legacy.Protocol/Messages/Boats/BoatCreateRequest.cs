using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class BoatCreateRequest
    {
        public BoatCreateRequest(string name, sbyte headerIndex, sbyte engineIndex, sbyte cannonIndex,
            sbyte equipmentIndex)
        {
            Name = name ?? throw new ArgumentNullException(nameof(name));
            HeaderIndex = headerIndex;
            EngineIndex = engineIndex;
            CannonIndex = cannonIndex;
            EquipmentIndex = equipmentIndex;
        }

        public string Name { get; }

        public sbyte HeaderIndex { get; }

        public sbyte EngineIndex { get; }

        public sbyte CannonIndex { get; }

        public sbyte EquipmentIndex { get; }

        public static BoatCreateRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var name = packet.ReadString();
            var headerIndex = unchecked((sbyte)packet.ReadByte());
            var engineIndex = unchecked((sbyte)packet.ReadByte());
            var cannonIndex = unchecked((sbyte)packet.ReadByte());

            return new BoatCreateRequest(name, headerIndex, engineIndex, cannonIndex,
                unchecked((sbyte)packet.ReadByte()));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Name);
            packet.WriteByte(unchecked((byte)HeaderIndex));
            packet.WriteByte(unchecked((byte)EngineIndex));
            packet.WriteByte(unchecked((byte)CannonIndex));
            packet.WriteByte(unchecked((byte)EquipmentIndex));
        }
    }
}
