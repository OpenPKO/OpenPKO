namespace OpenPKO.Client.Messages.Ships.Data
{
    public record ShipInfo(
        uint ShipId,
        string Name,
        string ShipTypeName,
        int MinAttack,
        int MaxAttack,
        int Speed,
        int AttackRange,
        int Defense,
        int FiringSpeed,
        int CargoCapacity);
}
