using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Account
{
    public class GateDisconnectNotice
    {
        public const int OfflineModeReason = -33;

        public GateDisconnectNotice(int reason)
        {
            Reason = reason;
        }

        public int Reason { get; }

        public static GateDisconnectNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GateDisconnectNotice(packet.ReadInt());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Reason);
        }
    }
}
