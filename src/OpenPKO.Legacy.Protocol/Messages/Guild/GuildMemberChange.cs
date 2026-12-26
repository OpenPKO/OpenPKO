using System;
using System.IO;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildMemberChange
    {
        private static readonly byte[] SubTypes =
            [GuildMemberSubType.Delete, GuildMemberSubType.Online, GuildMemberSubType.Offline];

        public GuildMemberChange(byte subType, uint characterId)
        {
            if (Array.IndexOf(SubTypes, subType) < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(subType), subType,
                    "A guild member change is a delete, an online or an offline.");
            }

            SubType = subType;
            CharacterId = characterId;
        }

        public byte SubType { get; }

        public uint CharacterId { get; }

        public static GuildMemberChange Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var subType = GuildMemberSubType.ExpectOneOf(packet, SubTypes, "guild member change");

            return new GuildMemberChange(subType, packet.ReadUInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(SubType);
            packet.WriteUInt(CharacterId);
        }
    }
}
