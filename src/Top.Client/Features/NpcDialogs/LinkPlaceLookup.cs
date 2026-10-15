using System;
using System.Linq;
using System.Numerics;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.NpcDialogs;

public class LinkPlaceLookup(MapTable maps, NpcTable npcs, AreaTable areas)
{
    public bool IsOnMap(string place, Vector2 point, string mapName, Func<Vector2, int> findAreaIdAt)
    {
        if (place.Length == 0)
        {
            return true;
        }

        if (maps.Any(map => map.DisplayName == place))
        {
            return place == mapName;
        }

        if (npcs.FirstOrDefault(npc => npc.Name == place) is { } placeNpc)
        {
            return placeNpc.MapName == mapName;
        }

        if (!areas.Any(area => area.Name == place))
        {
            return true;
        }

        return areas.TryGetById(findAreaIdAt(point), out var pointArea) && pointArea.Name == place;
    }
}
