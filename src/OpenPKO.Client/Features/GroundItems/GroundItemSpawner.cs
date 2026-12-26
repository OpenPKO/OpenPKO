using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.GroundItems;

public partial class GroundItemSpawner : Node3D
{
    private const float SeaLevel = 0f;

    private const float RayLength = 200f;

    private const float MinimumPickSize = 0.5f;

    private readonly Dictionary<uint, GroundItem> _items = new Dictionary<uint, GroundItem>();

    private ItemTable _itemTable = null!;

    private ModelFactory _modelFactory = null!;

    private EffectRenderer _effectRenderer = null!;

    private MapGrid _mapGrid = null!;

    private Localizer _localizer = null!;

    private IReadOnlySet<int> _filteredItemIds = new HashSet<int>();

    [Export] public PackedScene ItemScene { get; set; } = null!;

    public void Setup(ItemTable itemTable, ModelFactory modelFactory, EffectRenderer effectRenderer, MapGrid mapGrid,
        Localizer localizer, IReadOnlySet<int> filteredItemIds)
    {
        _itemTable = itemTable;
        _modelFactory = modelFactory;
        _effectRenderer = effectRenderer;
        _mapGrid = mapGrid;
        _localizer = localizer;
        _filteredItemIds = filteredItemIds;
    }

    public void Spawn(GroundItemAppearedEvent appeared, Character? source)
    {
        Despawn(appeared.WorldId);

        if (!_itemTable.TryGetById(appeared.ItemId, out var entry))
        {
            Log.Warning($"ground item {appeared.WorldId} is item {appeared.ItemId}, which the item table does not "
                        + "have, ignored");

            return;
        }

        if (entry.GroundModelPath == null)
        {
            Log.Warning($"ground item {appeared.WorldId} is item {entry.Id} '{entry.Name}', which has no ground "
                        + "model, ignored");

            return;
        }

        var item = ItemScene.Instantiate<GroundItem>();
        var position = appeared.Position;

        AddChild(item);
        item.Setup(appeared, entry,
            MapSpace.ToWorld(position.X, position.Y,
                Mathf.Max(_mapGrid.GroundHeightAt(position.X, position.Y), SeaLevel)),
            source, _filteredItemIds.Contains(entry.Id), _modelFactory, _effectRenderer, _localizer);

        _items[appeared.WorldId] = item;
    }

    public void Despawn(uint worldId)
    {
        if (_items.Remove(worldId, out var item))
        {
            FreeItem(item);
        }
    }

    public void DespawnAll()
    {
        foreach (var item in _items.Values)
        {
            FreeItem(item);
        }

        _items.Clear();
    }

    public GroundItem? Find(uint worldId)
    {
        return _items.GetValueOrDefault(worldId);
    }

    public GroundItem? Pick(PickRay ray, Vector2 pointer)
    {
        return _items.Values.Where(item => item.NameBox.Visible && item.NameBox.GetGlobalRect().HasPoint(pointer))
                   .MinBy(item => ray.Origin.DistanceSquaredTo(item.GlobalPosition))
               ?? BoundsPicker.PickNearest(ray, RayLength, _items.Values, MeasurePickBounds);
    }

    public void ShowNames(GroundItem? hovered, bool areAllShown)
    {
        var camera = GetViewport().GetCamera3D();

        foreach (var item in _items.Values)
        {
            var isHovered = item == hovered;

            item.SetHighlighted(isHovered);
            item.ShowName(isHovered || areAllShown, camera);
        }
    }

    public List<GroundItem> FindPickable(Vector2 centre, float range)
    {
        return _items.Values.Where(item => item.IsPickable && item.MapPosition.DistanceTo(centre) <= range).ToList();
    }

    public void ApplyLootFilter()
    {
        foreach (var item in _items.Values)
        {
            item.SetFiltered(_filteredItemIds.Contains(item.Entry.Id));
        }
    }

    private static Aabb? MeasurePickBounds(GroundItem item)
    {
        if (!item.Visible)
        {
            return null;
        }

        var bounds = item.GlobalTransform * (item.Bounds ?? new Aabb());
        var size = bounds.Size.Max(new Vector3(MinimumPickSize, MinimumPickSize, MinimumPickSize));

        return new Aabb(bounds.GetCenter() - (size / 2f), size);
    }

    private void FreeItem(GroundItem item)
    {
        RemoveChild(item);
        item.QueueFree();
    }
}
