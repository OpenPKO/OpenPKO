using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Talk
{
    public class FunctionPageQuest
    {
        public const byte Accept = 1;
        public const byte Delivery = 2;
        public const byte Pending = 4;

        public FunctionPageQuest(string title, byte state)
        {
            Title = title ?? throw new ArgumentNullException(nameof(title));
            State = state;
        }

        public string Title { get; }

        public byte State { get; }

        public static FunctionPageQuest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var title = packet.ReadString();

            return new FunctionPageQuest(title, packet.ReadByte());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteString(Title);
            packet.WriteByte(State);
        }
    }
}
