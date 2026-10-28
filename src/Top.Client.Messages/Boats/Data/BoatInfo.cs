namespace Top.Client.Messages.Boats.Data
{
    public record BoatInfo(
        uint BoatId,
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
