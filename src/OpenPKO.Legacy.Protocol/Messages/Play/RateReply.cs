using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Play
{
    public class RateReply
    {
        public RateReply(float rate)
        {
            Rate = rate;
        }

        public float Rate { get; }

        public static RateReply Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new RateReply(packet.ReadFloat());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteFloat(Rate);
        }
    }
}
