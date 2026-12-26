namespace OpenPKO.Client.Messages.NpcShop.Commands
{
    public class SellBagItemCommand : IServerCommand
    {
        public SellBagItemCommand(uint npcId, int bagSlot, int count)
        {
            NpcId = npcId;
            BagSlot = bagSlot;
            Count = count;
        }

        public uint NpcId { get; }

        public int BagSlot { get; }

        public int Count { get; }
    }
}
