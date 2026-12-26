namespace OpenPKO.Contracts.Tables.Characters.Bodies
{
    public static class TowerSlots
    {
        public const int Count = 3;

        public const int Driving = (int)TowerSlot.Head;

        public static int? ParentOf(int slot)
        {
            return slot switch
            {
                (int)TowerSlot.Head => (int)TowerSlot.Base,
                (int)TowerSlot.Tube => (int)TowerSlot.Head,
                _ => null
            };
        }
    }
}
