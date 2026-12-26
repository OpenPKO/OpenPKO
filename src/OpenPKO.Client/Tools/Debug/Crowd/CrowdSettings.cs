using System;
using System.Globalization;
using System.Linq;

namespace OpenPKO.Client.Tools.Debug.Crowd;

public record CrowdSettings(
    int Count = 300,
    int Seed = 1,
    CrowdArea Area = CrowdArea.Square,
    float CircleRadius = 20f,
    int WalkerPercent = 50,
    bool HasEffects = false,
    BenchmarkStep? LastStep = null,
    double IdleSeconds = 60)
{
    private const int MaxPercent = 100;

    private const double MinIdleSeconds = 30;

    public static CrowdSettings[]? ParseScenes(string text)
    {
        var texts = text.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (texts.Length == 0)
        {
            return [new CrowdSettings()];
        }

        var scenes = texts.Select(Parse).OfType<CrowdSettings>().ToArray();

        return scenes.Length == texts.Length ? scenes : null;
    }

    public static CrowdSettings? Parse(string text)
    {
        CrowdSettings? settings = new CrowdSettings();

        foreach (var pair in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (pair.Split('=', 2) is not [var name, var value])
            {
                return null;
            }

            settings = name switch
            {
                "count" when int.TryParse(value, CultureInfo.InvariantCulture, out var count) && count >= 0 =>
                    settings with { Count = count },
                "seed" when int.TryParse(value, CultureInfo.InvariantCulture, out var seed) =>
                    settings with { Seed = seed },
                "area" when Enum.TryParse<CrowdArea>(value, ignoreCase: true, out var area) && Enum.IsDefined(area) =>
                    settings with { Area = area },
                "radius" when float.TryParse(value, CultureInfo.InvariantCulture, out var radius) && radius > 0 =>
                    settings with { CircleRadius = radius },
                "walkers" when int.TryParse(value, CultureInfo.InvariantCulture, out var percent)
                    && percent is >= 0 and <= MaxPercent =>
                    settings with { WalkerPercent = percent },
                "effects" when bool.TryParse(value, out var hasEffects) => settings with { HasEffects = hasEffects },
                "steps" when Enum.TryParse<BenchmarkStep>(value, ignoreCase: true, out var step)
                    && Enum.IsDefined(step) =>
                    settings with { LastStep = step },
                "idle" when double.TryParse(value, CultureInfo.InvariantCulture, out var seconds)
                    && double.IsFinite(seconds) && seconds >= MinIdleSeconds =>
                    settings with { IdleSeconds = seconds },
                _ => null
            };

            if (settings == null)
            {
                return null;
            }
        }

        return settings;
    }
}
