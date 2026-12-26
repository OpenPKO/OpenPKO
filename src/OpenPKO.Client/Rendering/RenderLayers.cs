namespace OpenPKO.Client.Rendering;

public static class RenderLayers
{
    public const uint Effects = 1 << 2;

    public const uint DecalTargets = ~Effects;
}
