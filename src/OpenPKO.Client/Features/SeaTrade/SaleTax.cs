using System;

namespace OpenPKO.Client.Features.SeaTrade;

public static class SaleTax
{
    private const double BasePercent = 30;

    private const double PercentScale = 100;

    public static int PerItem(int price, CommercePermit? permit)
    {
        var points = permit is { TaxPoints: > 0 } ? permit.TaxPoints : 1;
        var rate = (Math.Max(0, BasePercent - Math.Sqrt(points)) + Math.Pow(points, -0.5)) / PercentScale;

        return (int)Math.Floor(price * rate + 0.5);
    }
}
