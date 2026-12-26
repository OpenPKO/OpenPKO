using OpenPKO.Client.Rendering.Effects;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public record EffectCounters(
    double ProcessMilliseconds,
    double SimulationMilliseconds,
    int EffectCount,
    int DrawCount,
    int InstanceCount)
{
    public static EffectCounters Read(EffectRenderer renderer)
    {
        return new EffectCounters(renderer.ProcessTime.TotalMilliseconds, renderer.SimulationTime.TotalMilliseconds,
            renderer.Manager.EffectCount, renderer.DrawCount, renderer.Manager.InstanceCount);
    }
}
