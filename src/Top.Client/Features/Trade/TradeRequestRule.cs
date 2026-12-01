using System;
using System.Linq;

namespace Top.Client.Features.Trade;

public static class TradeRequestRule
{
    public const int MinimumLevel = 6;

    private static readonly string[] ArenaMapNames = ["starena1", "starena2", "starena3"];

    public static TradeRequestBlock Check(bool isOnShip, bool isTargetOnShip, int level, string mapName)
    {
        if (isOnShip || isTargetOnShip)
        {
            return TradeRequestBlock.NotOnLand;
        }

        if (level < MinimumLevel)
        {
            return TradeRequestBlock.LowLevel;
        }

        return ArenaMapNames.Contains(mapName, StringComparer.OrdinalIgnoreCase)
            ? TradeRequestBlock.ArenaMap
            : TradeRequestBlock.None;
    }
}
