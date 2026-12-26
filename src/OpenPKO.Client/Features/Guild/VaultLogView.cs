using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Guild;

public partial class VaultLogView : VBoxContainer
{
    private readonly List<VaultLogRowView> _rows = [];

    private ItemTable _itemTable = null!;

    private Localizer _localizer = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    public void Setup(ItemTable itemTable, Localizer localizer)
    {
        _itemTable = itemTable;
        _localizer = localizer;
    }

    public void ShowLog(VaultLog log)
    {
        var rows = log.Rows;

        while (_rows.Count < rows.Count)
        {
            var row = RowScene.Instantiate<VaultLogRowView>();

            Rows.AddChild(row);
            _rows.Add(row);
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            _rows[index].Visible = index < rows.Count;

            if (index < rows.Count)
            {
                _rows[index].FillRow(rows[index], FindItemName(rows[index].ItemId), _localizer);
            }
        }

        EmptyLabel.Visible = log.IsEmpty;
    }

    private string? FindItemName(int? itemId)
    {
        if (itemId is not { } id)
        {
            return null;
        }

        return _itemTable.TryGetById(id, out var item)
            ? item.Name
            : _localizer.Text("vault.log.unknown-item", new Dictionary<string, object> { ["id"] = id });
    }
}
