using System;
using System.Collections.Generic;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Mission
{
    public class MissionContent
    {
        public const byte SelectOne = 0;
        public const byte SelectAll = 1;

        public MissionContent(IReadOnlyList<MissionNeed> needs, byte prizeSelectType, IReadOnlyList<MissionPrize> prizes,
            string description)
        {
            Needs = needs ?? throw new ArgumentNullException(nameof(needs));
            PrizeSelectType = prizeSelectType;
            Prizes = prizes ?? throw new ArgumentNullException(nameof(prizes));
            Description = description ?? throw new ArgumentNullException(nameof(description));

            if (needs.Count > byte.MaxValue || prizes.Count > byte.MaxValue)
            {
                throw new ArgumentException(
                    $"Mission content counts its needs and prizes in one byte each, and {needs.Count} needs and " +
                    $"{prizes.Count} prizes were given.");
            }
        }

        public IReadOnlyList<MissionNeed> Needs { get; }

        public byte PrizeSelectType { get; }

        public IReadOnlyList<MissionPrize> Prizes { get; }

        public string Description { get; }

        public static MissionContent Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var needs = new MissionNeed[packet.ReadByte()];

            for (var need = 0; need < needs.Length; need++)
            {
                needs[need] = MissionNeed.Read(packet);
            }

            var prizeSelectType = packet.ReadByte();
            var prizes = new MissionPrize[packet.ReadByte()];

            for (var prize = 0; prize < prizes.Length; prize++)
            {
                prizes[prize] = MissionPrize.Read(packet);
            }

            return new MissionContent(needs, prizeSelectType, prizes, packet.ReadString());
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteByte((byte)Needs.Count);

            foreach (var need in Needs)
            {
                need.Write(packet);
            }

            packet.WriteByte(PrizeSelectType);
            packet.WriteByte((byte)Prizes.Count);

            foreach (var prize in Prizes)
            {
                prize.Write(packet);
            }

            packet.WriteString(Description);
        }
    }
}
