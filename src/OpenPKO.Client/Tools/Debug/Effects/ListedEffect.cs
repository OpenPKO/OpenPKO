namespace OpenPKO.Client.Tools.Debug.Effects;

public record ListedEffect(string Name, bool IsParticleEffect)
{
    public string Path => IsParticleEffect ? $"particles/{Name}" : $"models/{Name}";
}
