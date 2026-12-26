using System;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Stall
{
    public class StallNameNotice
    {
        public StallNameNotice(uint characterId, string name)
        {
            CharacterId = characterId;
            Name = name ?? throw new ArgumentNullException(nameof(name));
        }

        public uint CharacterId { get; }

        public string Name { get; }

        public static StallNameNotice Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var characterId = packet.ReadUInt();

            return new StallNameNotice(characterId, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteUInt(CharacterId);
            packet.WriteString(Name);
        }
    }
}
