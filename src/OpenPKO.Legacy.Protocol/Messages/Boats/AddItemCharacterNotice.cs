using System;
using OpenPKO.Legacy.Protocol.Messages.Characters;
using OpenPKO.Legacy.Protocol.Messages.Play;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Boats
{
    public class AddItemCharacterNotice
    {
        public AddItemCharacterNotice(uint mainCharacterId, Boat boat)
        {
            MainCharacterId = mainCharacterId;
            Boat = boat ?? throw new ArgumentNullException(nameof(boat));
        }

        public uint MainCharacterId { get; }

        public Boat Boat { get; }

        public static AddItemCharacterNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var mainCharacterId = packet.ReadUInt();

            return new AddItemCharacterNotice(mainCharacterId, Boat.Read(packet, KitbagSlot.DefaultBoatItemIds));
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(MainCharacterId);
            Boat.Write(packet);
        }
    }
}
