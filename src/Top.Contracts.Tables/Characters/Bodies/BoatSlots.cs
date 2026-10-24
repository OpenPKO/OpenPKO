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

        public static int DummySlotOf(uint dummyId)
        {
            return dummyId switch
            {
                0 or 1 => (int)BoatSlot.Bow,
                4 or 5 or 6 => (int)BoatSlot.Engine,
                _ => (int)BoatSlot.Hull
            };
        }
    }
}
