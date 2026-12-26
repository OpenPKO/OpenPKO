using System;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;

namespace OpenPKO.Client.Features.Hud;

public partial class ShipFrame : Control
{
    private Localizer _localizer = null!;

    [Signal] public delegate void InfoRequestedEventHandler();

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public ShipPortrait Portrait { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label DurabilityLabel { get; set; } = null!;

    [Export] public HpBar DurabilityBar { get; set; } = null!;

    [Export] public Label FuelLabel { get; set; } = null!;

    [Export] public HudBar FuelBar { get; set; } = null!;

    [Export] public Control ExperienceRow { get; set; } = null!;

    [Export] public HudBar ExperienceLine { get; set; } = null!;

    [Export] public Label ExperienceLabel { get; set; } = null!;

    public override void _Ready()
    {
        Ring.GuiInput += RequestInfoByClick;
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, ShipTable shipTable,
        ShipPartTable shipPartTable, Localizer localizer)
    {
        _localizer = localizer;

        Portrait.Setup(characterTable, modelFactory, rigTable, shipTable, shipPartTable);
    }

    public void ShowShip(CharacterState ship)
    {
        var maxDurability = Math.Max(ship.MaxHp, 0);
        var durability = Math.Clamp(ship.Hp, 0, maxDurability);
        var maxFuel = Math.Max(ship.MaxSp, 0);
        var fuel = Math.Clamp(ship.Sp, 0, maxFuel);
        var isSunk = maxDurability > 0 && durability == 0;

        NameLabel.Text = ship.Name;
        LevelLabel.Text = ship.Level.ToString(CultureInfo.InvariantCulture);

        Ring.State = isSunk ? PortraitRingState.Dead : PortraitRingState.Normal;

        if (ship.ShipLook is { } shipLook)
        {
            Portrait.SetShip(ship.TypeId, shipLook);
        }

        Portrait.SetSunk(isSunk);

        DurabilityLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{durability} / {maxDurability}");
        DurabilityBar.UpdateAmount(durability, maxDurability);
        FuelLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{fuel} / {maxFuel}");
        FuelBar.UpdateAmount(fuel, maxFuel);

        ShowExperience(ship);
    }

    private void RequestInfoByClick(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            Ring.AcceptEvent();

            EmitSignal(SignalName.InfoRequested);
        }
    }

    private void ShowExperience(CharacterState ship)
    {
        ExperienceRow.Visible = ship.NextLevelThreshold > ship.LevelThreshold;

        if (ExperienceRow.Visible)
        {
            ExperienceText.SetExperience(ExperienceLine, ExperienceLabel, _localizer, ship.Experience, ship.LevelThreshold,
                ship.NextLevelThreshold);
        }
    }
}
