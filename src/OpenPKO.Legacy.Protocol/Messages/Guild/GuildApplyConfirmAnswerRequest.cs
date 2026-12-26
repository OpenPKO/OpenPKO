using System;
using Top.Legacy.Protocol.Packets;

namespace Top.Legacy.Protocol.Messages.Guild
{
    public class GuildApplyConfirmAnswerRequest
    {
        public GuildApplyConfirmAnswerRequest(bool isConfirmed)
        {
            IsConfirmed = isConfirmed;
        }

        public bool IsConfirmed { get; }

        public static GuildApplyConfirmAnswerRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new GuildApplyConfirmAnswerRequest(packet.ReadByte() != 0);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsConfirmed ? (byte)1 : (byte)0);
        }
    }
}
