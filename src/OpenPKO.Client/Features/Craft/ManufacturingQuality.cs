using System.Globalization;

namespace OpenPKO.Client.Features.Craft;

public static class ManufacturingQuality
{
    public const int Fail = 0;

    public const int Best = 11;

    private static readonly string[] WordKeys =
    [
        "craft.quality.failed", "craft.quality.abysmal", "craft.quality.terrible", "craft.quality.bad", "craft.quality.poor",
        "craft.quality.mediocre", "craft.quality.fair", "craft.quality.good", "craft.quality.great", "craft.quality.superb",
        "craft.quality.perfect",
    ];

    public static int Parse(string text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var quality)
               && quality is >= 1 and <= Best
            ? quality
            : Fail;
    }

    public static string WordKeyOf(int quality)
    {
        return WordKeys[quality is >= 1 and <= Best ? quality - 1 : 0];
    }
}
