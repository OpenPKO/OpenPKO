using System;
using System.Collections.Generic;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Contracts;
using OpenPKO.Legacy.Protocol.Messages.Characters;

namespace OpenPKO.Client.LegacyBridge.Inventory
{
    public static class EquipmentMapper
    {
        public static IReadOnlyList<BagItem?> ToEquipment(LookInfo look)
        {
            if (look == null)
            {
                throw new ArgumentNullException(nameof(look));
            }

            var equipment = new BagItem?[LookInfo.LinkCount];

            for (var link = 0; link < look.Links.Count; link++)
            {
                var grid = look.Links[link];

                equipment[link] = IsMarker(grid) ? null : BagSyncMapper.ToBagItem(grid);
            }

            return equipment;
        }

        public static byte ToLinkId(EquipmentSlot slot)
        {
            return checked((byte)slot);
        }

        private static bool IsMarker(ItemGrid grid)
        {
            return grid.Id is LookInfo.BothHandsMarker or LookInfo.TotemMarker;
        }
    }
}
