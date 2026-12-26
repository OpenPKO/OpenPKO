namespace OpenPKO.Client.Rendering.Effects;

public static class RandomSourceExtensions
{
    private const int FractionSteps = 1000;

    public static int NextBelow(this IRandomSource random, int max)
    {
        return max == 0 ? 0 : random.Next() % max;
    }

    public static bool NextSign(this IRandomSource random)
    {
        return random.NextBelow(2) != 0;
    }

    public static float NextFloat(this IRandomSource random, float max)
    {
        if (max == 0)
        {
            return 0;
        }

        if (max == 1)
        {
            return (float)(random.Next() % FractionSteps) / FractionSteps;
        }

        var whole = random.NextBelow((int)max);
        var fraction = max - (int)max;

        if (fraction > 0)
        {
            return whole + ((float)random.NextBelow((int)(fraction * FractionSteps)) / FractionSteps);
        }

        return whole + ((float)(random.Next() % FractionSteps) / FractionSteps);
    }

    public static float NextFloat(this IRandomSource random, float min, float max)
    {
        return min == max ? max : min + random.NextFloat(max - min);
    }
}
