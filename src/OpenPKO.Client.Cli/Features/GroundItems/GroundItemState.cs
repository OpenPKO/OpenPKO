using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Top.Client.Cli.Core;
using Top.Client.Messages.Account.Events;
using Top.Client.Messages.Events;
using Top.Client.Messages.Play.Events;
using Top.Contracts.Tables;
using Top.Contracts.Tables.Items;

namespace Top.Client.Cli.Features.GroundItems;

public class GroundItemState
{
    private readonly Dictionary<uint, GroundItemAppearedEvent> _items = [];

    private readonly string _contentFolder;

    private ItemTable? _itemTable;

    public GroundItemState(ScenarioSession session, string contentFolder)
    {
        if (session == null)
        {
            throw new ArgumentNullException(nameof(session));
        }

        _contentFolder = contentFolder;

        session.Subscribe<LoginSucceededEvent>(_ => _items.Clear());
        session.Subscribe<MapEnteredEvent>(_ => _items.Clear());
        session.Subscribe<DisconnectedEvent>(_ => _items.Clear());
        session.Subscribe<GroundItemAppearedEvent>(appeared => _items[appeared.WorldId] = appeared);
        session.Subscribe<GroundItemDisappearedEvent>(disappeared => _items.Remove(disappeared.WorldId));
    }

    public GroundItemAppearedEvent? FindNearest(string itemName, Vector2 position)
    {
        var itemTable = ReadItemTable();

        return _items.Values
            .Where(item => itemTable.TryGetById(item.ItemId, out var entry) && entry.Name == itemName)
            .MinBy(item => Vector2.DistanceSquared(item.Position, position));
    }

    public List<GroundItemAppearedEvent> FindInRange(Vector2 position, float range)
    {
        return _items.Values
            .Where(item => item.SceneEvent == null && Vector2.Distance(item.Position, position) <= range)
            .ToList();
    }

    private ItemTable ReadItemTable()
    {
        if (_itemTable != null)
        {
            return _itemTable;
        }

        var path = Path.Combine(_contentFolder, ItemTable.Path);

        if (!File.Exists(path))
        {
            throw new StepFailedException($"no item table at {path}, convert the content first");
        }

        using var stream = File.OpenRead(path);

        return _itemTable = new ItemTable(new TableFormat().Read<ItemEntry>(stream));
    }
}
