using System;
using System.Globalization;
using Godot;
using Top.Client.Features.Boats;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;

namespace Top.Client.Features.Hud;

public partial class BoatFrame : Control
{
    private Localizer _localizer = null!;

    [Signal] public delegate void InfoRequestedEventHandler();

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public BoatPortrait Portrait { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label DurabilityLabel { get; set; } = null!;

    [Export] public HealthBar DurabilityBar { get; set; } = null!;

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

    public void ShowBoat(CharacterState boat)
    {
        var maxDurability = Math.Max(boat.MaxHealth, 0);
        var durability = Math.Clamp(boat.Health, 0, maxDurability);
        var maxFuel = Math.Max(boat.MaxMana, 0);
        var fuel = Math.Clamp(boat.Mana, 0, maxFuel);
        var isSunk = maxDurability > 0 && durability == 0;

        NameLabel.Text = boat.Name;
        LevelLabel.Text = boat.Level.ToString(CultureInfo.InvariantCulture);

        Ring.State = isSunk ? PortraitRingState.Dead : PortraitRingState.Normal;

        if (boat.ShipLook is { } shipLook)
        {
            Portrait.ShowBoat(boat.TypeId, shipLook);
        }

        Portrait.SetSunk(isSunk);

        DurabilityLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{durability} / {maxDurability}");
        DurabilityBar.UpdateAmount(durability, maxDurability);
        FuelLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{fuel} / {maxFuel}");
        FuelBar.UpdateAmount(fuel, maxFuel);

        ShowExperience(boat);
    }

    private void RequestInfoByClick(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            Ring.AcceptEvent();

            EmitSignal(SignalName.InfoRequested);
        }
    }

    private void ShowExperience(CharacterState boat)
    {
        ExperienceRow.Visible = boat.NextLevelThreshold > boat.LevelThreshold;

        if (ExperienceRow.Visible)
        {
            ExperienceText.Show(ExperienceLine, ExperienceLabel, _localizer, boat.Experience, boat.LevelThreshold,
                boat.NextLevelThreshold);
        }
    }
}
