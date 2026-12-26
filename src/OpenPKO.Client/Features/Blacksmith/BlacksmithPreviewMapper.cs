using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Blacksmith;

public class BlacksmithPreviewMapper(ItemTable items, GemTable gems, ItemTooltipMapper tooltips, Localizer localizer)
{
    public BlacksmithPreview Map(BlacksmithSession session, CharacterInventory inventory, CharacterState player,
        DateTimeOffset now)
    {
        if (FindMainPlacedItem(session, inventory) is not { } main)
        {
            return BlacksmithPreview.None;
        }

        var rows = session.Kind switch
        {
            ForgeKind.Forge => ListForgeRows(session, inventory, main),
            ForgeKind.Socket => ListAddedSocketRows(session, main),
            ForgeKind.Combine => ListCombineRows(session, main),
            ForgeKind.Effectiveness => ListEffectivenessRows(session, main),
            ForgeKind.EquipmentUpgrade => ListUpgradeRows(session, inventory),
            ForgeKind.GemExtraction => ListExtractionRows(session, main),
            _ => [],
        };

        return new BlacksmithPreview(tooltips.Map(main.Entry, main.Instance, ItemPlace.Bag, player, now), rows);
    }

    public string? FindCombinedGemText(BlacksmithSession session, CharacterInventory inventory)
    {
        return session.Kind == ForgeKind.Combine && FindMainPlacedItem(session, inventory) is { } gem
            ? ToGemText(gem.Instance.MaxEnergy, gem.Entry.Name)
            : null;
    }

    private PlacedItem? FindMainPlacedItem(BlacksmithSession session, CharacterInventory inventory)
    {
        var slots = session.Slots;

        return ForgeKindDefinition.Of(session.Kind).MainSlotIndexes
            .Where(slot => slot < slots.Count)
            .Select(slot => FindPlacedItem(slots[slot].Item, inventory))
            .FirstOrDefault(item => item != null);
    }

    private PlacedItem? FindPlacedItem(BlacksmithSlotItem? slotItem, CharacterInventory inventory)
    {
        return slotItem is { } filled && inventory.Bag[filled.BagSlot] is { } instance
                                      && instance.ItemId == filled.ItemId
                                      && items.TryGetById(filled.ItemId, out var entry)
            ? new PlacedItem(entry, instance)
            : null;
    }

    private PlacedItem? FindPlacedItemOfKind(BlacksmithSession session, BlacksmithSlotKind kind,
        CharacterInventory inventory)
    {
        return session.Slots.Where(slot => slot.Kind == kind)
            .Select(slot => FindPlacedItem(slot.Item, inventory))
            .FirstOrDefault(item => item != null);
    }

    private List<BlacksmithPreviewRow> ListForgeRows(BlacksmithSession session, CharacterInventory inventory,
        PlacedItem main)
    {
        var sockets = ItemGemSockets.Read(main.Instance.ForgeParameter);
        var change = session.HasAllItems
                     && FindPlacedItemOfKind(session, BlacksmithSlotKind.AttributeGem, inventory) is { } attributeGem
                     && gems.FirstOrDefault(gem => gem.ItemId == attributeGem.Entry.Id) is { } gemEntry
            ? FindForgedSocket(sockets, gemEntry)
            : null;
        var rows = ListSocketRows(sockets, change);

        rows.Add(new BlacksmithPreviewRow(localizer.Text("blacksmith.row.forge-level"),
            ToForgeLevelText(sockets.ForgeLevel),
            change != null ? ToForgeLevelText(sockets.ForgeLevel + 1) : null));

        return rows;
    }

    private SocketChange? FindForgedSocket(ItemGemSockets sockets, GemEntry gem)
    {
        for (var socket = 0; socket < ItemGemSockets.SocketCount; socket++)
        {
            if (sockets.Gems[socket] is { } inserted && inserted.GemId == gem.Id)
            {
                return new SocketChange(socket, ToLevelText(inserted.Level + 1));
            }
        }

        for (var socket = 0; socket < sockets.OpenCount && socket < ItemGemSockets.SocketCount; socket++)
        {
            if (sockets.Gems[socket] == null)
            {
                return new SocketChange(socket, ToGemText(1, gem.Name));
            }
        }

        return null;
    }

    private List<BlacksmithPreviewRow> ListAddedSocketRows(BlacksmithSession session, PlacedItem main)
    {
        var sockets = ItemGemSockets.Read(main.Instance.ForgeParameter);
        var change = session.HasAllItems && sockets.OpenCount < BlacksmithSession.SocketLimit
                                     && sockets.OpenCount < ItemGemSockets.SocketCount
            ? new SocketChange(sockets.OpenCount, localizer.Text("inventory.tooltip.empty-socket"))
            : null;

        return ListSocketRows(sockets, change);
    }

    private List<BlacksmithPreviewRow> ListExtractionRows(BlacksmithSession session, PlacedItem main)
    {
        var sockets = ItemGemSockets.Read(main.Instance.ForgeParameter);

        if (!session.HasAllItems || session.PliersSocketNumber is not { } socket
            || sockets.Gems[socket - 1] is not { } gem)
        {
            return ListSocketRows(sockets, null);
        }

        var rows = ListSocketRows(sockets, new SocketChange(socket - 1, gem.Level > 1
            ? ToLevelText(gem.Level - 1)
            : localizer.Text("inventory.tooltip.empty-socket")));

        rows.Add(new BlacksmithPreviewRow(localizer.Text("blacksmith.row.you-get"),
            ToGemText(gem.Level, FindGemName(gem.GemId)), GemColor: FindGemColor(gem.GemId),
            Tone: BlacksmithPreviewRowTone.Changed));

        return rows;
    }

    private List<BlacksmithPreviewRow> ListSocketRows(ItemGemSockets sockets, SocketChange? change)
    {
        var rows = new List<BlacksmithPreviewRow>();

        for (var socket = 0; socket < ItemGemSockets.SocketCount; socket++)
        {
            var label = localizer.Text("blacksmith.row.socket",
                new Dictionary<string, object> { ["number"] = socket + 1 });
            var newValue = change?.Index == socket ? change.NewValue : null;

            if (sockets.Gems[socket] is { } gem)
            {
                rows.Add(new BlacksmithPreviewRow(label, ToGemText(gem.Level, FindGemName(gem.GemId)), newValue,
                    FindGemColor(gem.GemId)));
            }
            else if (socket < sockets.OpenCount)
            {
                rows.Add(new BlacksmithPreviewRow(label, localizer.Text("inventory.tooltip.empty-socket"), newValue,
                    HasEmptySocket: true, Tone: BlacksmithPreviewRowTone.Tertiary));
            }
            else
            {
                rows.Add(new BlacksmithPreviewRow(label, localizer.Text("blacksmith.value.no-socket"), newValue,
                    Tone: BlacksmithPreviewRowTone.Tertiary));
            }
        }

        return rows;
    }

    private List<BlacksmithPreviewRow> ListCombineRows(BlacksmithSession session, PlacedItem gem)
    {
        var level = gem.Instance.MaxEnergy;
        var kindKey = gem.Entry.TypeId == BlacksmithSession.AttributeGemTypeId
            ? "blacksmith.slot.attribute-gem"
            : "blacksmith.slot.refining-gem";

        return
        [
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.kind"), localizer.Text(kindKey)),
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.level"), ToLevelText(level),
                session.HasAllItems ? ToLevelText(level + 1) : null),
        ];
    }

    private List<BlacksmithPreviewRow> ListEffectivenessRows(BlacksmithSession session, PlacedItem equipment)
    {
        var level = ItemTooltipMapper.ItemLevelOf(equipment.Instance);
        var limit = BlacksmithSession.EffectivenessLimit;

        return
        [
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.effectiveness"), ToLevelText(level),
                session.HasAllItems && level < limit ? ToLevelText(level + 1) : null),
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.top-level"), ToLevelText(limit)),
        ];
    }

    private List<BlacksmithPreviewRow> ListUpgradeRows(BlacksmithSession session, CharacterInventory inventory)
    {
        if (!session.HasAllItems
            || FindPlacedItemOfKind(session, BlacksmithSlotKind.UpgradeStone, inventory) is not { } stone)
        {
            return [];
        }

        return
        [
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.stone"), stone.Entry.Name),
            new BlacksmithPreviewRow(localizer.Text("blacksmith.row.result"),
                localizer.Text("blacksmith.value.stronger-item"), Tone: BlacksmithPreviewRowTone.Tertiary),
        ];
    }

    private string ToGemText(int level, string name)
    {
        return localizer.Text("inventory.tooltip.socket-gem",
            new Dictionary<string, object> { ["level"] = level, ["name"] = name });
    }

    private string ToLevelText(int level)
    {
        return localizer.Text("blacksmith.value.level", new Dictionary<string, object> { ["level"] = level });
    }

    private string ToForgeLevelText(int level)
    {
        return localizer.Text("blacksmith.value.forge-level", new Dictionary<string, object> { ["level"] = level });
    }

    private string FindGemName(int gemId)
    {
        return gems.TryGetById(gemId, out var gem) ? gem.Name : string.Empty;
    }

    private Color? FindGemColor(int gemId)
    {
        return gems.TryGetById(gemId, out var gem) ? ItemTooltipMapper.ColorOf(gem) : null;
    }

    private record PlacedItem(ItemEntry Entry, BagItem Instance);

    private record SocketChange(int Index, string NewValue);
}
