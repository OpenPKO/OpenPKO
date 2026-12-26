namespace OpenPKO.Client.Features.Settings;

public static class UiScaleExtensions
{
    public static int ToPercent(this UiScale scale)
    {
        return (int)scale;
    }

    public static float ToFactor(this UiScale scale)
    {
        return scale.ToPercent() / 100f;
    }
}
