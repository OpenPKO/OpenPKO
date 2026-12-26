namespace OpenPKO.Client.Features.Ships;

public record MainCharacterSwitchStep(uint? BindId = null, uint? DetachId = null)
{
    public static readonly MainCharacterSwitchStep None = new();
}
