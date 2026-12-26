using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Friends
{
    public class GmInfoMember
    {
        public GmInfoMember(uint characterId, string name, string motto, ushort icon)
        {
            CharacterId = characterId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Motto = motto ?? throw new ArgumentNullException(nameof(motto));
            Icon = icon;
        }

        public uint CharacterId { get; }

        public string Name { get; }

        public string Motto { get; }

        public ushort Icon { get; }

        public static GmInfoMember Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var characterId = packet.ReadUInt();
            var name = packet.ReadString();
            var motto = packet.ReadString();

            return new GmInfoMember(characterId, name, motto, packet.ReadUShort());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(CharacterId);
            packet.WriteString(Name);
            packet.WriteString(Motto);
            packet.WriteUShort(Icon);
        }
    }
}
