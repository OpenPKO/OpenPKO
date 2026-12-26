namespace OpenPKO.Contracts.Tables.Characters.Bodies
{
    public static class ShipSlots
    {
        public const int PropellerCount = 4;

        public const int Count = (int)ShipSlot.Propeller1 + PropellerCount;

        public const int Driving = (int)ShipSlot.Hull;

        public static int? ParentOf(int slot)
        {
            return slot == (int)ShipSlot.Hull ? null : (int)ShipSlot.Hull;
        }

        public static int DummySlotOf(uint dummyId)
        {
            return dummyId switch
            {
                0 or 1 => (int)ShipSlot.Bow,
                4 or 5 or 6 => (int)ShipSlot.Engine,
                _ => (int)ShipSlot.Hull
            };
        }
    }
}
