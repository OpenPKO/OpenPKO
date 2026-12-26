namespace OpenPKO.Client.Messages.Inventory.Data
{
    public enum BagSyncType
    {
        Initial = 0,
        Equip = 1,
        Unequip = 2,
        Pick = 3,
        Throw = 4,
        Switch = 5,
        Trade = 6,
        FromNpc = 7,
        ToNpc = 8,
        System = 9,
        ForgeSuccess = 10,
        ForgeFailure = 11,
        Bank = 12,
        Attribute = 13,
    }
}
