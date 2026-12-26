using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Legacy.Protocol.Messages.LifeSkill
{
    public class LifeSkillItemRequest
    {
        private static readonly int[] BagSlotCounts = { 6, 4, 6, 6 };

        private static readonly int[] AnsweredTypes = { 2, 3 };

        public LifeSkillItemRequest(int type, uint npcId, IReadOnlyList<short> bagSlots, short? answer)
        {
            if (bagSlots == null)
            {
                throw new ArgumentNullException(nameof(bagSlots));
            }

            if (type < 0 || type >= BagSlotCounts.Length)
            {
                throw new ArgumentException($"A life skill request has a type from 0 to {BagSlotCounts.Length - 1}, "
                                            + $"not {type}.", nameof(type));
            }

            if (bagSlots.Count != BagSlotCounts[type])
            {
                throw new ArgumentException($"A life skill request of type {type} has {BagSlotCounts[type]} bag "
                                            + $"slots, not {bagSlots.Count}.", nameof(bagSlots));
            }

            if (answer.HasValue != AnsweredTypes.Contains(type))
            {
                throw new ArgumentException($"A life skill request of type {type} "
                                            + (answer.HasValue ? "has no answer." : "ends with an answer."),
                    nameof(answer));
            }

            Type = type;
            NpcId = npcId;
            BagSlots = bagSlots.ToArray();
            Answer = answer;
        }

        public int Type { get; }

        public uint NpcId { get; }

        public IReadOnlyList<short> BagSlots { get; }

        public short? Answer { get; }

        public static LifeSkillItemRequest Read(PacketReader packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            var type = packet.ReadInt();
            var npcId = packet.ReadUInt();

            if (type < 0 || type >= BagSlotCounts.Length)
            {
                throw new InvalidDataException($"A life skill request has no type {type}.");
            }

            var bagSlots = new short[BagSlotCounts[type]];

            for (var slot = 0; slot < bagSlots.Length; slot++)
            {
                bagSlots[slot] = packet.ReadShort();
            }

            return new LifeSkillItemRequest(type, npcId, bagSlots,
                AnsweredTypes.Contains(type) ? packet.ReadShort() : (short?)null);
        }

        public void Write(PacketWriter packet)
        {
            if (packet == null)
            {
                throw new ArgumentNullException(nameof(packet));
            }

            packet.WriteInt(Type);
            packet.WriteUInt(NpcId);

            foreach (var bagSlot in BagSlots)
            {
                packet.WriteShort(bagSlot);
            }

            if (Answer is short answer)
            {
                packet.WriteShort(answer);
            }
        }
    }
}
