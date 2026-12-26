using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberInfo
    {
        public GuildMemberInfo(bool isOnline, uint characterId, string name, string motto, string job, short level,
            ushort icon, uint permission)
        {
            IsOnline = isOnline;
            CharacterId = characterId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Motto = motto ?? throw new ArgumentNullException(nameof(motto));
            Job = job ?? throw new ArgumentNullException(nameof(job));
            Level = level;
            Icon = icon;
            Permission = permission;
        }

        public bool IsOnline { get; }

        public uint CharacterId { get; }

        public string Name { get; }

        public string Motto { get; }

        public string Job { get; }

        public short Level { get; }

        public ushort Icon { get; }

        public uint Permission { get; }

        public static GuildMemberInfo Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var isOnline = packet.ReadByte() != 0;
            var characterId = packet.ReadUInt();
            var name = packet.ReadString();
            var motto = packet.ReadString();
            var job = packet.ReadString();
            var level = packet.ReadShort();
            var icon = packet.ReadUShort();

            return new GuildMemberInfo(isOnline, characterId, name, motto, job, level, icon, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsOnline ? (byte)1 : (byte)0);
            packet.WriteUInt(CharacterId);
            packet.WriteString(Name);
            packet.WriteString(Motto);
            packet.WriteString(Job);
            packet.WriteShort(Level);
            packet.WriteUShort(Icon);
            packet.WriteUInt(Permission);
        }
    }
}
