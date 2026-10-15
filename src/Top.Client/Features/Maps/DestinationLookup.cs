using System;
using Godot;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.Maps;

public class DestinationLookup(MapEntry map, AreaTable areas, MapGrid mapGrid)
{
    private const byte NoArea = 0;

    private const ushort PlayerKillingRegion = 0x4;

    public Destination FindAt(Vector2 mapPoint)
    {
        var tileX = (int)Math.Floor(mapPoint.X);
        var tileY = (int)Math.Floor(mapPoint.Y);
        var area = FindArea(mapGrid.IslandAt(tileX, tileY));

        return new Destination(area?.Name ?? map.DisplayName ?? map.Name, ToZoneType(area),
            FindZoneRule(tileX, tileY));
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

    private ZoneRule FindZoneRule(int tileX, int tileY)
    {
        if (mapGrid.IsSafeAreaAt(tileX, tileY))
        {
            return ZoneRule.Safe;
        }

        return (mapGrid.RegionAt(tileX, tileY) & PlayerKillingRegion) != 0 ? ZoneRule.PlayerKilling : ZoneRule.Battle;
    }

    private AreaEntry? FindArea(byte areaId)
    {
        return areaId != NoArea && areas.TryGetById(areaId, out var area) ? area : null;
    }
}
