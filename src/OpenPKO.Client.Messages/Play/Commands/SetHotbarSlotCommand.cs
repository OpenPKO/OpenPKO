using System;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Messages.Play.Commands
{
    public class SetHotbarSlotCommand : IServerCommand
    {
        public const int SlotCount = 36;

        public SetHotbarSlotCommand(uint worldId, int index, HotbarSlot slot)
        {
            if (index < 0 || index >= SlotCount)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index,
                    $"A hotbar slot index is 0 to {SlotCount - 1}.");
            }

            WorldId = worldId;
            Index = index;
            Slot = slot ?? throw new ArgumentNullException(nameof(slot));
        }

        public uint WorldId { get; }

        public int Index { get; }

        public HotbarSlot Slot { get; }
    }
}
