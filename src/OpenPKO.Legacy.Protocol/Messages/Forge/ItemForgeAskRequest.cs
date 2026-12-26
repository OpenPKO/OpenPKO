using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeAskRequest
    {
        public const int GroupCount = 5;

        private const byte Sure = 1;

        private const byte NotSure = 0;

        public ItemForgeAskRequest(byte type, IReadOnlyList<ItemForgeGroup> groups)
        {
            if (groups == null)
            {
                throw new ArgumentNullException(nameof(groups));
            }

            if (groups.Count > GroupCount)
            {
                throw new ArgumentException($"A forge ask has {GroupCount} groups at most, not {groups.Count}.",
                    nameof(groups));
            }

            IsSure = true;
            Type = type;
            Groups = groups.Concat(Enumerable.Range(0, GroupCount - groups.Count)
                    .Select(_ => new ItemForgeGroup(Array.Empty<ItemForgeCell>())))
                .ToArray();
        }

        private ItemForgeAskRequest()
        {
            Groups = Array.Empty<ItemForgeGroup>();
        }

        public bool IsSure { get; }

        public byte Type { get; }

        public IReadOnlyList<ItemForgeGroup> Groups { get; }

        public static ItemForgeAskRequest Cancel()
        {
            return new ItemForgeAskRequest();
        }

        public static ItemForgeAskRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (packet.ReadByte() == NotSure)
            {
                return Cancel();
            }

            var type = packet.ReadByte();
            var groups = new ItemForgeGroup[GroupCount];

            for (var group = 0; group < GroupCount; group++)
            {
                var cells = new ItemForgeCell[packet.ReadUShort()];

                for (var cell = 0; cell < cells.Length; cell++)
                {
                    var bagSlot = packet.ReadUShort();

                    cells[cell] = new ItemForgeCell(bagSlot, packet.ReadUShort());
                }

                groups[group] = new ItemForgeGroup(cells);
            }

            return new ItemForgeAskRequest(type, groups);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            if (!IsSure)
            {
                packet.WriteByte(NotSure);

                return;
            }

            packet.WriteByte(Sure);
            packet.WriteByte(Type);

            foreach (var group in Groups)
            {
                packet.WriteUShort(checked((ushort)group.Cells.Count));

                foreach (var cell in group.Cells)
                {
                    packet.WriteUShort(cell.BagSlot);
                    packet.WriteUShort(cell.Count);
                }
            }
        }
    }
}
