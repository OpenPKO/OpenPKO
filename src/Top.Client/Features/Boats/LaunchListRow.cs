using System.Collections.Generic;
using Godot;
using Top.Client.Messages.Boats.Data;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;

namespace Top.Client.Features.Boats;

public partial class LaunchListRow : Button
{
    private const int VesselDeedItemId = 3988;

    private static readonly IReadOnlyDictionary<DockBoatState, StateTag> StateTags =
        new Dictionary<DockBoatState, StateTag>
        {
            [DockBoatState.Ready] = new("launch-list.state.ready", LaunchListStyle.Tag),
            [DockBoatState.Damaged] = new("launch-list.state.damaged", LaunchListStyle.WarningTag),
            [DockBoatState.LowFuel] = new("launch-list.state.low-fuel", LaunchListStyle.WarningTag),
            [DockBoatState.Sunk] = new("launch-list.state.sunk", LaunchListStyle.ErrorTag)
        };

    private ShipTable _shipTable = null!;

    private ItemTable _itemTable = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    [Export] public BoatPortrait Portrait { get; set; } = null!;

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

    public void ShowEntry(LaunchListEntry entry)
    {
        Disabled = !entry.CanLaunch;

        NameLabel.Text = entry.Name;
        NameLabel.ThemeTypeVariation = entry.CanLaunch ? LaunchListStyle.Name : LaunchListStyle.DisabledName;

        ShowState(entry.State);
        ShowBoat(entry);
    }

    private void ShowState(DockBoatState? state)
    {
        var tag = state is { } known ? StateTags[known] : null;

        TagLabel.Visible = tag != null;

        if (tag != null)
        {
            TagLabel.ThemeTypeVariation = tag.Variation;
            _localizer.Bind(TagLabel, Label.PropertyName.Text, tag.TextKey);
        }
    }

    private void ShowBoat(LaunchListEntry entry)
    {
        var ownBoat = entry.OwnBoat;
        var shipLook = ownBoat?.ShipLook;

        Portrait.Visible = shipLook != null;
        DeedIcon.Visible = shipLook == null;

        if (ownBoat != null && shipLook != null)
        {
            Portrait.ShowBoat(ownBoat.TypeId, shipLook);
            Portrait.SetSunk(!entry.CanLaunch);
        }
        else
        {
            ShowDeedIcon();
        }

        var typeName = shipLook != null && _shipTable.TryGetById(shipLook.ShipId, out var ship) ? ship.Name : null;

        TypeLabel.Visible = typeName != null;
        TypeLabel.Text = typeName ?? string.Empty;
    }

    private async void ShowDeedIcon()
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
