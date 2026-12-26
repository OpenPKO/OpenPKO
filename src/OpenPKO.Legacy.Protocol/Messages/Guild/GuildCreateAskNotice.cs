using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Guild
{
    public class GuildCreateAskNotice
    {
        public static GuildCreateAskNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildCreateAskNotice();
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }
        }
    }
}
