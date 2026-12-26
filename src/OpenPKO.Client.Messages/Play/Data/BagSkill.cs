namespace OpenPKO.Client.Messages.Play.Data
{
    public record BagSkill(int Id, bool IsActive, int Level, int SpCost, int EnduranceCost, int EnergyCost,
        float Cooldown, CastArea Area);
}
