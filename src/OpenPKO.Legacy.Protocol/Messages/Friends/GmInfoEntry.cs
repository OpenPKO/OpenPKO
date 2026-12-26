using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Friends
{
    public class GmInfoEntry
    {
        public GmInfoEntry(GmInfoMember member, byte status)
        {
            Member = member ?? throw new ArgumentNullException(nameof(member));
            Status = status;
        }

        public GmInfoMember Member { get; }

        public byte Status { get; }

        public bool IsOnline => Status != 0;

        public static GmInfoEntry Read(PacketReader packet)
        {
            var member = GmInfoMember.Read(packet);

            return new GmInfoEntry(member, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            Member.Write(packet);
            packet.WriteByte(Status);
        }
    }
}
