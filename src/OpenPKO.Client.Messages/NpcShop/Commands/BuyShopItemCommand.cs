using OpenPKO.Client.Messages.NpcShop.Data;

namespace OpenPKO.Client.Messages.NpcShop.Commands
{
    public class BuyShopItemCommand : IServerCommand
    {
        public BuyShopItemCommand(uint npcId, NpcShopPageKind page, int index, int bagSlot, int count)
        {
            NpcId = npcId;
            Page = page;
            Index = index;
            BagSlot = bagSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public NpcShopPageKind Page { get; }

        public int Index { get; }

        public int BagSlot { get; }

        public int Count { get; }
    }
}
