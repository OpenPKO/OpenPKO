using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Features.Ships;

public partial class ShipBuildWindow : WindowFrame
{
    private static readonly IReadOnlyDictionary<ShipBuildSlot, string> PartKeys =
        new Dictionary<ShipBuildSlot, string>
        {
            [ShipBuildSlot.Hull] = "ship-build.part.hull",
            [ShipBuildSlot.Engine] = "ship-build.part.engine",
            [ShipBuildSlot.Bow] = "ship-build.part.bow",
            [ShipBuildSlot.Cannon] = "ship-build.part.cannon",
            [ShipBuildSlot.Component] = "ship-build.part.component"
        };

    private static readonly string[] StatKeys =
    [
        "ship-info.stat.attack", "ship-info.stat.firing-speed", "hud.durability", "ship-info.stat.defense",
        "hud.fuel", "ship-build.stat.fuel-usage", "ship-info.stat.speed", "ship-info.stat.capacity",
    ];

    private readonly Dictionary<ShipBuildSlot, ShipBuildPartRow> _partRows = [];

    private readonly List<ShipBuildStatRow> _statRows = [];

    private Localizer _localizer = null!;

    private ShipBuildDraft? _draft;

    [Signal] public delegate void PartStepRequestedEventHandler(int slot, int direction);

    [Signal] public delegate void BuildRequestedEventHandler(string name);

    [Signal] public delegate void CancelledEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public ShipPortrait Portrait { get; set; } = null!;

    [Export] public LineEdit NameField { get; set; } = null!;

    [Export] public Container Parts { get; set; } = null!;

    [Export] public Container Stats { get; set; } = null!;

    [Export] public Label CostChangeLabel { get; set; } = null!;

    [Export] public Label CostLabel { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    [Export] public PackedScene PartRowScene { get; set; } = null!;

    [Export] public PackedScene StatRowScene { get; set; } = null!;

    public bool IsOpen => Visible;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += Cancel;
        CancelButton.Pressed += Cancel;
        ConfirmButton.Pressed += Confirm;
        NameField.MaxLength = ShipBuildDraft.MaximumNameLength;
        NameField.TextChanged += _ => EnableConfirmButton();
        NameField.TextSubmitted += _ => Confirm();
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable,
        ShipTable shipTable, ShipPartTable shipPartTable, Localizer localizer)
    {
        _localizer = localizer;

        localizer.Bind(TitleLabel, Label.PropertyName.Text, "ship-build.title");
        Portrait.Setup(characterTable, modelFactory, rigTable, shipTable, shipPartTable);
        AddPartRows();
        AddStatRows();

        localizer.LanguageChanged += Refresh;
        TreeExiting += () => localizer.LanguageChanged -= Refresh;
    }

    public void Open(ShipBuildDraft draft)
    {
        _draft = draft;

        NameField.Text = string.Empty;
        Refresh();
        EnableConfirmButton();
        Show();
    }

    public void ShowChange(ShipBuildDraft draft)
    {
        if (!Visible)
        {
            return;
        }

        _draft = draft;

        Refresh();
    }

    public void Close()
    {
        Hide();

        _draft = null;
    }

    public void Cancel()
    {
        if (!Visible)
        {
            return;
        }

        Close();

        EmitSignal(SignalName.Cancelled);
    }

    private void AddPartRows()
    {
        foreach (var slot in Enum.GetValues<ShipBuildSlot>())
        {
            var row = PartRowScene.Instantiate<ShipBuildPartRow>();

            Parts.AddChild(row);
            _localizer.Bind(row.KeyLabel, Label.PropertyName.Text, PartKeys[slot]);
            row.StepRequested += direction => EmitSignal(SignalName.PartStepRequested, (int)slot, direction);
            _partRows[slot] = row;
        }
    }

    private void AddStatRows()
    {
        foreach (var key in StatKeys)
        {
            var row = StatRowScene.Instantiate<ShipBuildStatRow>();

            Stats.AddChild(row);
            _localizer.Bind(row.KeyLabel, Label.PropertyName.Text, key);
            _statRows.Add(row);
        }
    }

    private void Refresh()
    {
        if (_draft == null)
        {
            return;
        }

        Note = _draft.Build.ShipTypeName;

        ShowShip(_draft);
        SetParts(_draft);
        SetStats(_draft);
        ShowCost(_draft);
    }

    private void ShowShip(ShipBuildDraft draft)
    {
        Portrait.Visible = draft is { Ship: not null, Look: not null };

        if (draft is { Ship: { } ship, Look: { } look })
        {
            Portrait.SetShip(ship.CharacterId, look);
        }
    }

    private void SetParts(ShipBuildDraft draft)
    {
        foreach (var (slot, row) in _partRows)
        {
            row.SetPart(draft.FindPartName(slot), draft.CanChange(slot), draft.IsChanged(slot));
        }
    }

    private void SetStats(ShipBuildDraft draft)
    {
        var stats = draft.Build.Stats;
        var start = draft.StartBuild.Stats;
        var maximum = draft.Ship?.MaximumStats;

        SetAttack(_statRows[0], stats, start, maximum?.Attack);
        SetStat(_statRows[1], stats.FiringSpeed, start.FiringSpeed, maximum?.FiringSpeed);
        SetStat(_statRows[2], stats.Durability, start.Durability, maximum?.Durability);
        SetStat(_statRows[3], stats.Defense, start.Defense, maximum?.Defense);
        SetStat(_statRows[4], stats.Fuel, start.Fuel, maximum?.Fuel);
        SetStat(_statRows[5], stats.FuelUsage, start.FuelUsage, maximum?.FuelUsage);
        SetStat(_statRows[6], stats.Speed, start.Speed, maximum?.Speed);
        SetStat(_statRows[7], stats.CargoCapacity, start.CargoCapacity, maximum?.Capacity);
    }

    private void SetAttack(ShipBuildStatRow row, ShipBuildStats stats, ShipBuildStats start, int? maximum)
    {
        var value = _localizer.Text("ship-info.attack",
            new Dictionary<string, object> { ["minimum"] = stats.MinAttack, ["maximum"] = stats.MaxAttack });
        var minimumChange = stats.MinAttack - start.MinAttack;
        var maximumChange = stats.MaxAttack - start.MaxAttack;
        var change = minimumChange != 0 || maximumChange != 0
            ? $"{ToSignedText(minimumChange)} / {ToSignedText(maximumChange)}"
            : string.Empty;

        row.SetStat(value, MeasureRatio(stats.MaxAttack, maximum), MeasureRatio(start.MaxAttack, maximum), change,
            maximumChange < 0);
    }

    private static void SetStat(ShipBuildStatRow row, int value, int start, int? maximum)
    {
        var change = value - start;

        row.SetStat(value.ToString(CultureInfo.InvariantCulture), MeasureRatio(value, maximum),
            MeasureRatio(start, maximum), change != 0 ? ToSignedText(change) : string.Empty, change < 0);
    }

    private void ShowCost(ShipBuildDraft draft)
    {
        var cost = draft.Build.Stats.Cost;
        var change = cost - draft.StartBuild.Stats.Cost;

        CostLabel.Text = cost.ToString("N0", CultureInfo.InvariantCulture);
        CostChangeLabel.Visible = change != 0;
        CostChangeLabel.Text = ToSignedText(change);
        CostChangeLabel.ThemeTypeVariation = change > 0 ? ShipBuildStyle.CostChange : ShipBuildStyle.SuccessCostChange;
    }

    private static float MeasureRatio(int value, int? maximum)
    {
        if (maximum is > 0)
        {
            return (float)value / maximum.Value;
        }

        return value > 0 ? 1f : 0f;
    }

    private static string ToSignedText(int change)
    {
        return change > 0
            ? string.Create(CultureInfo.InvariantCulture, $"+{change}")
            : change.ToString(CultureInfo.InvariantCulture);
    }

    private void EnableConfirmButton()
    {
        ConfirmButton.Disabled = !ShipBuildDraft.IsValidName(NameField.Text);
    }

    private void Confirm()
    {
        if (_draft != null && ShipBuildDraft.IsValidName(NameField.Text))
        {
            EmitSignal(SignalName.BuildRequested, NameField.Text);
        }
    }
}
