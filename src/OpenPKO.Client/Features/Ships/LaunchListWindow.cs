using System.Collections.Generic;
using System.Linq;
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

public partial class LaunchListWindow : Control
{
    private static readonly IReadOnlyDictionary<DockListType, string> ListKeys =
        new Dictionary<DockListType, string>
        {
            [DockListType.Trade] = "trade",
            [DockListType.Launch] = "launch",
            [DockListType.Repair] = "repair",
            [DockListType.Salvage] = "salvage",
            [DockListType.Supply] = "supply",
            [DockListType.Upgrade] = "upgrade"
        };

    private readonly List<LaunchListRow> _rows = [];

    private readonly ButtonGroup _rowGroup = new();

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private ItemTable _itemTable = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private uint _npcId;

    private DockListType _listType;

    [Signal] public delegate void ShipSelectedEventHandler(uint npcId, int listType, int shipIndex);

    [Signal] public delegate void CancelledEventHandler(uint npcId);

    [Export] public Control Center { get; set; } = null!;

    [Export] public WindowFrame Frame { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button LaunchButton { get; set; } = null!;

    public bool IsOpen => Center.Visible;

    private int? SelectedIndex
    {
        get
        {
            var index = _rows.FindIndex(row => row.ButtonPressed);

            return index >= 0 ? index : null;
        }
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, ShipTable shipTable,
        ShipPartTable shipPartTable, ItemTable itemTable, TextureCache textureCache, Localizer localizer)
    {
        _characterTable = characterTable;
        _modelFactory = modelFactory;
        _rigTable = rigTable;
        _shipTable = shipTable;
        _shipPartTable = shipPartTable;
        _itemTable = itemTable;
        _textureCache = textureCache;
        _localizer = localizer;
    }

    public override void _Ready()
    {
        CloseButton.Pressed += Cancel;
        CancelButton.Pressed += Cancel;
        LaunchButton.Pressed += LaunchSelectedShip;
    }

    public void Open(uint npcId, DockListType listType, IReadOnlyList<LaunchListEntry> entries)
    {
        _npcId = npcId;
        _listType = listType;

        while (_rows.Count < entries.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            var row = _rows[index];

            row.Visible = index < entries.Count;
            row.ButtonPressed = false;

            if (index < entries.Count)
            {
                row.ShowEntry(entries[index], entries[index].CanSelect(listType));
            }
        }

        _localizer.Bind(Frame.TitleLabel, Label.PropertyName.Text, $"launch-list.title.{ListKeys[listType]}");
        _localizer.Bind(LaunchButton, Button.PropertyName.Text, $"launch-list.action.{ListKeys[listType]}");

        if (_rows.Take(entries.Count).FirstOrDefault(row => !row.Disabled) is { } first)
        {
            first.ButtonPressed = true;
        }

        EnableLaunchButton();
        Center.Show();
    }

    public void Close()
    {
        Center.Hide();
    }

    private void Cancel()
    {
        Close();

        EmitSignal(SignalName.Cancelled, _npcId);
    }

    private LaunchListRow AddRow()
    {
        var row = RowScene.Instantiate<LaunchListRow>();

        row.Setup(_characterTable, _modelFactory, _rigTable, _shipTable, _shipPartTable, _itemTable, _textureCache,
            _localizer);
        row.ButtonGroup = _rowGroup;
        row.Toggled += _ => EnableLaunchButton();

        Rows.AddChild(row);

        return row;
    }

    private void EnableLaunchButton()
    {
        LaunchButton.Disabled = SelectedIndex == null;
    }

    private void LaunchSelectedShip()
    {
        if (SelectedIndex is not { } shipIndex)
        {
            return;
        }

        Close();

        EmitSignal(SignalName.ShipSelected, _npcId, (int)_listType, shipIndex);
    }
}
