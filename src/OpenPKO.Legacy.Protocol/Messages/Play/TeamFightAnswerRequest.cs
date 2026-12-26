using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Play
{
    public class TeamFightAnswerRequest
    {
        private const byte Yes = 1;

        private const byte No = 0;

        public TeamFightAnswerRequest(bool isYes)
        {
            IsYes = isYes;
        }

        public bool IsYes { get; }

        public static TeamFightAnswerRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            return new TeamFightAnswerRequest(packet.ReadByte() != No);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte(IsYes ? Yes : No);
        }
    }
}
