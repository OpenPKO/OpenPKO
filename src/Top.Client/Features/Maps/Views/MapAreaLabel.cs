using System.Collections.Generic;
using Godot;
using Top.Contracts.Tables.World;

namespace Top.Client.Features.Maps.Views;

public readonly record struct MapAreaLabel(string Name, Vector2 Position, bool IsCity)
{
    private static readonly Vector2 TileCentre = new Vector2(0.5f, 0.5f);

    public static IReadOnlyList<MapAreaLabel> List(MapGrid grid, AreaTable areas)
    {
        var labels = new List<MapAreaLabel>();

        foreach (var label in grid.AreaLabels)
        {
            if (areas.TryGetById(label.AreaId, out var area) && !string.IsNullOrEmpty(area.Name))
            {
                labels.Add(new MapAreaLabel(area.Name, new Vector2(label.X, label.Y) + TileCentre,
                    area.Kind == AreaKind.City));
            }
        }

        return labels;
    }
}
