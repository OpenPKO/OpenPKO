using System;
using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps;

public class ZoneWatcher(MapEntry map, MapGrid mapGrid, DestinationLookup lookup)
{
    private const byte NoArea = 0;

    private Vector2I? _tile;

    private byte _areaId;

    private ZoneRule _rule;

    public event Action<Destination>? AreaAnnounced;

    public event Action<byte>? AreaEntered;

    public event Action<ZoneRule>? RuleChanged;

    public void CheckZoneAt(Vector2 mapPoint)
    {
        var tile = new Vector2I((int)Math.Floor(mapPoint.X), (int)Math.Floor(mapPoint.Y));

        if (tile == _tile)
        {
            return;
        }

        var isFirstTile = _tile == null;
        var areaId = FindAreaId(tile);
        var rule = mapGrid.ZoneRuleAt(tile.X, tile.Y);
        var isNewArea = areaId != _areaId;
        var isNewRule = rule != _rule;

        _tile = tile;
        _areaId = areaId;
        _rule = rule;

        if (isFirstTile || isNewArea)
        {
            AreaEntered?.Invoke(areaId);
        }

        if (isFirstTile)
        {
            return;
        }

        if (isNewArea)
        {
            Announce(lookup.FindAt(mapPoint));
        }

        if (isNewRule)
        {
            RuleChanged?.Invoke(rule);
        }
    }

    public void ChangePlayerKilling(PlayerKillingFlags flags, Vector2 mapPoint)
    {
        var isOn = (flags & PlayerKillingFlags.Map) != 0;

        if (isOn == mapGrid.IsPlayerKillingOn)
        {
            return;
        }

        mapGrid.IsPlayerKillingOn = isOn;

        Announce(lookup.FindAt(mapPoint));
    }

    private void Announce(Destination destination)
    {
        if (map.ShowsAreaNames || destination.ZoneRule == ZoneRule.PlayerKilling)
        {
            AreaAnnounced?.Invoke(destination);
        }
    }

    private byte FindAreaId(Vector2I tile)
    {
        var areaId = mapGrid.IslandAt(tile.X, tile.Y);

        return areaId == NoArea && _tile != null && mapGrid.IsLandAt(tile.X, tile.Y) ? _areaId : areaId;
    }
}
