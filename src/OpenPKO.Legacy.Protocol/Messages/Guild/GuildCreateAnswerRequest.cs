using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildCreateAnswerRequest
    {
        public GuildCreateAnswerRequest(bool isConfirmed, string guildName, string password)
        {
            IsConfirmed = isConfirmed;
            GuildName = guildName ?? throw new ArgumentNullException(nameof(guildName));
            Password = password ?? throw new ArgumentNullException(nameof(password));
        }

        public bool IsConfirmed { get; }

        public string GuildName { get; }

        public string Password { get; }

        public static GuildCreateAnswerRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var isConfirmed = packet.ReadByte() != 0;
            var guildName = packet.ReadString();

            return new GuildCreateAnswerRequest(isConfirmed, guildName, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsConfirmed ? (byte)1 : (byte)0);
            packet.WriteString(GuildName);
            packet.WriteString(Password);
        }
    }
}
