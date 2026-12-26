using System;
using System.Collections.Generic;

namespace Top.Legacy.Protocol.Messages.Forge
{
    public class ItemForgeGroup
    {
        public ItemForgeGroup(IReadOnlyList<ItemForgeCell> cells)
        {
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
        }

        public IReadOnlyList<ItemForgeCell> Cells { get; }
    }
}
