using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Features.Ships;

public partial class LaunchListRow : PressablePanel
{
    private const int VesselDeedItemId = 3988;

    private static readonly IReadOnlyDictionary<DockShipState, StateTag> StateTags =
        new Dictionary<DockShipState, StateTag>
        {
            [DockShipState.Ready] = new("launch-list.state.ready", LaunchListStyle.Tag),
            [DockShipState.Damaged] = new("launch-list.state.damaged", LaunchListStyle.WarningTag),
            [DockShipState.LowFuel] = new("launch-list.state.low-fuel", LaunchListStyle.WarningTag),
            [DockShipState.Sunk] = new("launch-list.state.sunk", LaunchListStyle.ErrorTag)
        };

    private ShipTable _shipTable = null!;

    private ItemTable _itemTable = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    [Export] public ShipPortrait Portrait { get; set; } = null!;

    [Export] public TextureRect DeedIcon { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label TypeLabel { get; set; } = null!;

    [Export] public Label TagLabel { get; set; } = null!;

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, ShipTable shipTable,
        ShipPartTable shipPartTable, ItemTable itemTable, TextureCache textureCache, Localizer localizer)
    {
        _shipTable = shipTable;
        _itemTable = itemTable;
        _textureCache = textureCache;
        _localizer = localizer;

        Portrait.Setup(characterTable, modelFactory, rigTable, shipTable, shipPartTable);
    }

    public void ShowEntry(LaunchListEntry entry, bool canSelect)
    {
        Disabled = !canSelect;

        NameLabel.Text = entry.Name;
        NameLabel.ThemeTypeVariation = canSelect ? LaunchListStyle.Name : LaunchListStyle.DisabledName;

        ShowState(entry.State);
        ShowShip(entry);
    }

    private void ShowState(DockShipState? state)
    {
        var tag = state is { } known ? StateTags[known] : null;

        TagLabel.Visible = tag != null;

        if (tag != null)
        {
            TagLabel.ThemeTypeVariation = tag.Variation;
            _localizer.Bind(TagLabel, Label.PropertyName.Text, tag.TextKey);
        }
    }

    private void ShowShip(LaunchListEntry entry)
    {
        var ownShip = entry.OwnShip;
        var shipLook = ownShip?.ShipLook;

        Portrait.Visible = shipLook != null;
        DeedIcon.Visible = shipLook == null;

        if (ownShip != null && shipLook != null)
        {
            Portrait.SetShip(ownShip.TypeId, shipLook);
            Portrait.SetSunk(entry.IsSunk);
        }
        else
        {
            SetDeedIcon();
        }

        var typeName = shipLook != null && _shipTable.TryGetById(shipLook.ShipId, out var ship) ? ship.Name : null;

        TypeLabel.Visible = typeName != null;
        TypeLabel.Text = typeName ?? string.Empty;
    }

    private async void SetDeedIcon()
    {
        if (DeedIcon.Texture != null || !_itemTable.TryGetById(VesselDeedItemId, out var deed))
        {
            return;
        }

        var texture = await _textureCache.Read(deed.IconPath);

        if (IsInstanceValid(this))
        {
            DeedIcon.Texture = texture;
        }
    }

    private record StateTag(string TextKey, StringName Variation);
}
