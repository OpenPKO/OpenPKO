namespace Top.Contracts.Tables.Characters.Bodies
{
    public static class BoatSlots
    {
        public const int PropellerCount = 4;

        public const int Count = (int)BoatSlot.Propeller1 + PropellerCount;

        public const int Driving = (int)BoatSlot.Hull;

        public static int? ParentOf(int slot)
        {
            return slot == (int)BoatSlot.Hull ? null : (int)BoatSlot.Hull;
        }
    }
}
