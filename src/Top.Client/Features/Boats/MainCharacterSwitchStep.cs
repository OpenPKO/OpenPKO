namespace Top.Client.Features.Boats;

public record MainCharacterSwitchStep(uint? BindId = null, uint? DetachId = null)
{
    public static readonly MainCharacterSwitchStep None = new();
}
