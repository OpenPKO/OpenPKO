using System;
using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Data;
using OpenPKO.Legacy.Protocol.Messages.LifeSkill;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge.Craft
{
    public static class CraftItemsEncoder
    {
        private const short EmptyBagSlot = -1;

        public static void Encode(StartCraftCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new LifeSkillItemRequest(CraftSkillMapper.ToType(command.Skill), command.NpcId,
                    ToBagSlots(command.BagSlots),
                    ToAnswer(CraftRequestLayout.Of(command.Skill).StartAnswer))
                .Write(packet);
        }

        public static void Encode(FinishCraftCommand command, PacketWriter packet)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            new LifeSkillItemRequest(CraftSkillMapper.ToType(command.Skill), command.NpcId,
                    ToBagSlots(command.BagSlots), ToAnswer(command.Answer))
                .Write(packet);
        }

        private static short? ToAnswer(int? answer)
        {
            return answer is { } value ? checked((short)value) : null;
        }

        private static short[] ToBagSlots(IReadOnlyList<int?> bagSlots)
        {
            return bagSlots.Select(bagSlot => bagSlot is { } filled ? checked((short)filled) : EmptyBagSlot)
                .ToArray();
        }
    }
}
