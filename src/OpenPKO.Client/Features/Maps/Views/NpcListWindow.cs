using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Maps.Views;

public partial class NpcListWindow : WindowFrame
{
    private const string MonsterLevelKey = "map.monster-level";

    private readonly List<NpcListRow> _rows = [];

    private IReadOnlyList<MapListRow> _npcs = [];

    private IReadOnlyList<MapListRow> _monsters = [];

    private Localizer _localizer = null!;

    private int _playerLevel;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void MapClickedEventHandler(Vector2 mapPoint);

    [Signal]
    public delegate void MonsterInfoRequestedEventHandler(int monsterId);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Button NpcsTab { get; set; } = null!;

    [Export] public Button MonstersTab { get; set; } = null!;

    [Export] public LineEdit SearchField { get; set; } = null!;

    [Export] public Container Rows { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public PackedScene RowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        NpcsTab.Pressed += ShowRows;
        MonstersTab.Pressed += ShowRows;
        SearchField.TextChanged += _ => ShowRows();
        VisibilityChanged += () =>
        {
            if (Visible)
            {
                ShowRows();
            }
        };
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void SetPlaces(string mapName, IReadOnlyList<MapListRow> npcs, IReadOnlyList<MapListRow> monsters)
    {
        Title = mapName;
        _npcs = npcs;
        _monsters = monsters;

        if (Visible)
        {
            ShowRows();
        }
    }

    public void SetPlayerLevel(int level)
    {
        if (level == _playerLevel)
        {
            return;
        }

        _playerLevel = level;

        if (Visible && MonstersTab.ButtonPressed)
        {
            ShowRows();
        }
    }

    private void ShowRows()
    {
        var isMonsters = MonstersTab.ButtonPressed;
        var rows = MapListRow.Filter(isMonsters ? _monsters : _npcs, SearchField.Text);

        while (_rows.Count < rows.Count)
        {
            _rows.Add(AddRow());
        }

        for (var index = 0; index < _rows.Count; index++)
        {
            _rows[index].Visible = index < rows.Count;

            if (index >= rows.Count)
            {
                continue;
            }

            if (isMonsters)
            {
                ShowMonster(_rows[index], rows[index]);
            }
            else
            {
                _rows[index].ShowNpc(rows[index]);
            }
        }

        EmptyLabel.Visible = rows.Count == 0;
    }

    private void ShowMonster(NpcListRow row, MapListRow monster)
    {
        row.ShowMonster(monster,
            _localizer.Text(MonsterLevelKey, new Dictionary<string, object> { ["level"] = monster.Level }),
            MapWindowStyle.SelectLevelColorName(Nameplate.SelectLevelColor(monster.Level - _playerLevel)));
    }

    private void PressRow(MapListRow row)
    {
        if (row.Monster is { } monster && Input.IsKeyPressed(Key.Alt))
        {
            EmitSignal(SignalName.MonsterInfoRequested, monster.Id);
        }
        else
        {
            EmitSignal(SignalName.MapClicked, row.Position);
        }
    }

    private NpcListRow AddRow()
    {
        var row = RowScene.Instantiate<NpcListRow>();

        row.Pressed += () => PressRow(row.Row);
        Rows.AddChild(row);

        return row;
    }
}
