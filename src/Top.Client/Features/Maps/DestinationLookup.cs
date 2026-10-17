using System;
using Godot;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.Maps;

public class DestinationLookup(MapEntry map, AreaTable areas, MapGrid mapGrid, Func<string, string> seaRegionTitle,
    AreaRuleLookup? areaRules = null)
{
    private const byte NoArea = 0;

    public Destination FindAt(Vector2 mapPoint)
    {
        var tileX = (int)Math.Floor(mapPoint.X);
        var tileY = (int)Math.Floor(mapPoint.Y);
        var areaId = mapGrid.IslandAt(tileX, tileY);
        var area = FindArea(areaId);

        return new Destination(area?.Name ?? seaRegionTitle(map.DisplayName ?? map.Name), ToZoneType(area),
            areaRules?.FindByAreaId(areaId) ?? mapGrid.ZoneRuleAt(tileX, tileY));
    }

    private static ZoneType? ToZoneType(AreaEntry? area)
    {
        return area switch
        {
            null => null,
            { Kind: AreaKind.City } => ZoneType.City,
            _ => ZoneType.Field
        };
    }

    private AreaEntry? FindArea(byte areaId)
    {
        return areaId != NoArea && areas.TryGetById(areaId, out var area) ? area : null;
    }
}
