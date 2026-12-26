namespace OpenPKO.Client.Messages.Ships.Data
{
    public record ShipBuildStats(
        int Cost,
        int MinAttack,
        int MaxAttack,
        int Durability,
        int Speed,
        int AttackRange,
        int Defense,
        int Fuel,
        int FuelUsage,
        int FiringSpeed,
        int CargoCapacity);
}
