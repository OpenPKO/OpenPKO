using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Top.Client.Features.Quests;
using Top.Client.Messages.Quests.Data;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.NpcDialogs;

public class LinkPlaceLookup(MapTable maps, NpcTable npcs, AreaTable areas)
{
    private const char LinkPointStart = '(';

    private const float MaximumLinkCoordinate = 4096f;

    public static bool IsPlaceLink(MarkupPart part)
    {
        return part is { Kind: MarkupPartKind.Link, Point: { } point }
               && point.X <= MaximumLinkCoordinate && point.Y <= MaximumLinkCoordinate;
    }

    public bool IsOnMap(MarkupPart part, string mapName, Func<Vector2, int> findAreaIdAt)
    {
        if (!IsPlaceLink(part) || part.Point is not { } point)
        {
            return false;
        }

        var place = part.Text[..part.Text.LastIndexOf(LinkPointStart)].Trim();

        return IsOnMap(place, point, mapName, findAreaIdAt);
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
