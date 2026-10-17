using System;
using System.Globalization;

namespace Top.Client.Tools.Debug.Crowd;

public record CrowdSettings(
    int Count = 300,
    int Seed = 1,
    CrowdArea Area = CrowdArea.Square,
    float CircleRadius = 20f,
    int WalkerPercent = 50)
{
    private const int MaxPercent = 100;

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
