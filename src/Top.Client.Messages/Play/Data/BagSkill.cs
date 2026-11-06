namespace Top.Client.Messages.Play.Data
{
    public record BagSkill(int Id, bool IsActive, int Level, int ManaCost, int EnduranceCost, int EnergyCost,
        float Cooldown, CastArea Area);
}
