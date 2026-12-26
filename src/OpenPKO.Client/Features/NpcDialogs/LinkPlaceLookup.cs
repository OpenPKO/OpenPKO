using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.NpcDialogs;

public class LinkPlaceLookup(MapTable maps, NpcTable npcs, AreaTable areas)
{
    private const float NearNpcDistance = 12f;

    public static bool IsPlaceLink(MarkupPart part)
    {
        return part is { Kind: MarkupPartKind.Link, Point: not null };
    }

    public bool IsOnMap(MarkupPart part, string mapName, Func<Vector2, int> findAreaIdAt)
    {
        return part is { Kind: MarkupPartKind.Link, Point: { } point }
               && IsOnMap(part.Place, point, mapName, findAreaIdAt);
    }

    public IReadOnlyList<Vector2> ListQuestPoints(IEnumerable<LoggedQuest> quests, string mapName,
        Func<Vector2, int> findAreaIdAt)
    {
        return quests
            .Select(quest => quest.Details)
            .OfType<QuestDetails>()
            .SelectMany(details => NpcDialog.ParseServerText(details.Text).Concat(details.Objectives
                .Where(objective => objective.Kind == QuestObjectiveKind.Text)
                .SelectMany(objective => MarkupParser.Parse(objective.Text))))
            .Where(part => IsOnMap(part, mapName, findAreaIdAt))
            .Select(part => part.Point)
            .OfType<Vector2>()
            .Distinct()
            .ToList();
    }

    private bool IsOnMap(string place, Vector2 point, string mapName, Func<Vector2, int> findAreaIdAt)
    {
        if (place.Length > 0 && maps.Any(map => map.DisplayName == place))
        {
            return place == mapName;
        }

        if (place.Length > 0 && npcs.FirstOrDefault(npc => npc.Name == place) is { } placeNpc)
        {
            return placeNpc.MapName == mapName;
        }

        if (place.Length > 0 && areas.Any(area => area.Name == place))
        {
            return areas.TryGetById(findAreaIdAt(point), out var pointArea) && pointArea.Name == place;
        }

        return FindMapOfNearNpcs(point) is not { } nearMap || nearMap == mapName;
    }

    private string? FindMapOfNearNpcs(Vector2 point)
    {
        var nearMaps = npcs
            .Where(npc => Vector2.Distance(new Vector2(npc.Position.X, npc.Position.Y), point) <= NearNpcDistance)
            .Select(npc => npc.MapName)
            .Distinct()
            .Take(2)
            .ToList();

        return nearMaps.Count == 1 ? nearMaps[0] : null;
    }
}
