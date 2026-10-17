using System.Collections.Generic;

namespace Top.Client.Features.Maps;

public class AreaRuleLookup
{
    private const byte NoArea = 0;

    private readonly Dictionary<byte, ZoneRule> _rules;

    private AreaRuleLookup(Dictionary<byte, ZoneRule> rules)
    {
        _rules = rules;
    }

    public static AreaRuleLookup Build(MapGrid mapGrid)
    {
        var safeCounts = new int[byte.MaxValue + 1];
        var battleCounts = new int[byte.MaxValue + 1];

        foreach (var tile in mapGrid.FindLandTiles())
        {
            var counts = MapGrid.ToZoneRule(tile) == ZoneRule.Safe ? safeCounts : battleCounts;

            counts[tile.Island]++;
        }

        var rules = new Dictionary<byte, ZoneRule>();

        for (var areaId = NoArea + 1; areaId <= byte.MaxValue; areaId++)
        {
            if (safeCounts[areaId] + battleCounts[areaId] > 0)
            {
                rules[(byte)areaId] = safeCounts[areaId] > battleCounts[areaId] ? ZoneRule.Safe : ZoneRule.Battle;
            }
        }

        return new AreaRuleLookup(rules);
    }

    public ZoneRule? FindByAreaId(byte areaId)
    {
        return _rules.TryGetValue(areaId, out var rule) ? rule : null;
    }
}
