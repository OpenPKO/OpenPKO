using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Play
{
    public class DieReturnRequest
    {
        public DieReturnRequest(byte reliveType)
        {
            ReliveType = reliveType;
        }

        public byte ReliveType { get; }

        public static DieReturnRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new DieReturnRequest(packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(ReliveType);
        }
    }
}
