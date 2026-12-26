using System;
using System.Collections.Generic;

namespace OpenPKO.Legacy.Protocol.Messages.Forge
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
