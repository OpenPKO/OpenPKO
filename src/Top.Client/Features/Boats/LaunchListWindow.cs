using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;

namespace Top.Client.Features.Boats;

public partial class LaunchListWindow : Control
{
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

    [Signal] public delegate void BoatSelectedEventHandler(uint npcId, int boatIndex);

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
        CloseButton.Pressed += Close;
        CancelButton.Pressed += Close;
        LaunchButton.Pressed += LaunchSelectedBoat;
    }

    public void Open(uint npcId, IReadOnlyList<LaunchListEntry> entries)
    {
        _npcId = npcId;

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
                row.ShowEntry(entries[index]);
            }
        }

        if (_rows.Take(entries.Count).FirstOrDefault(row => !row.Disabled) is { } first)
        {
            first.ButtonPressed = true;
        }

        ShowLaunchButton();
        Center.Show();
    }

    public void Close()
    {
        Center.Hide();
    }

    private LaunchListRow AddRow()
    {
        var row = RowScene.Instantiate<LaunchListRow>();

        row.Setup(_characterTable, _modelFactory, _rigTable, _shipTable, _shipPartTable, _itemTable, _textureCache,
            _localizer);
        row.ButtonGroup = _rowGroup;
        row.Toggled += _ => ShowLaunchButton();

        Rows.AddChild(row);

        return row;
    }

    private void ShowLaunchButton()
    {
        LaunchButton.Disabled = SelectedIndex == null;
    }

    private void LaunchSelectedBoat()
    {
        if (SelectedIndex is not { } boatIndex)
        {
            return;
        }

        Close();

        EmitSignal(SignalName.BoatSelected, _npcId, boatIndex);
    }
}
