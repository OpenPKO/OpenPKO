using System;
using System.Globalization;
using Godot;
using Top.Client.Features.Characters.Portrait;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;

namespace Top.Client.Features.Hud;

public partial class PlayerFrame : Control
{
    private bool _isDead;

    private bool _isLeader;

    private Localizer _localizer = null!;

    [Signal] public delegate void MenuRequestedEventHandler(Vector2 position);

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public CharacterPortrait Portrait { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public HudNameLabel NameLabel { get; set; } = null!;

    [Export] public Label JobLabel { get; set; } = null!;

    [Export] public Control HealthNumbers { get; set; } = null!;

    [Export] public Label HealthLabel { get; set; } = null!;

    [Export] public Label MaxHealthLabel { get; set; } = null!;

    [Export] public Label DeadLabel { get; set; } = null!;

    [Export] public HealthBar HealthBar { get; set; } = null!;

    [Export] public HudBar ManaBar { get; set; } = null!;

    [Export] public HudBar ExperienceLine { get; set; } = null!;

    [Export] public Label ExperienceLabel { get; set; } = null!;

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, ItemTable itemTable,
        Localizer localizer)
    {
        _localizer = localizer;

        Portrait.Setup(characterTable, modelFactory, rigTable, itemTable);
    }

    public void ShowCharacter(CharacterState character, JobTable jobs)
    {
        var maxHealth = Math.Max(character.MaxHealth, 0);
        var health = Math.Clamp(character.Health, 0, maxHealth);
        var maxMana = Math.Max(character.MaxMana, 0);
        var mana = Math.Clamp(character.Mana, 0, maxMana);
        var isDead = health == 0;

        LevelLabel.Text = character.Level.ToString(CultureInfo.InvariantCulture);
        NameLabel.Text = character.Name;
        JobLabel.Text = jobs.NameOf(character.Job);

        NameLabel.IsDead = isDead;

        _isDead = isDead;
        SetRing();

        Portrait.ShowCharacter(character.TypeId, character.Look);
        Portrait.SetDead(isDead);

        HealthNumbers.Visible = !isDead;
        DeadLabel.Visible = isDead;
        HealthLabel.Text = health.ToString(CultureInfo.InvariantCulture);
        MaxHealthLabel.Text = $" / {maxHealth.ToString(CultureInfo.InvariantCulture)}";

        HealthBar.UpdateAmount(health, maxHealth);
        ManaBar.UpdateAmount(isDead ? 0 : mana, maxMana);

        ExperienceText.SetExperience(ExperienceLine, ExperienceLabel, _localizer, character.Experience, character.LevelThreshold,
            character.NextLevelThreshold);
    }

    public void SetLeader(bool isLeader)
    {
        _isLeader = isLeader;
        SetRing();
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            AcceptEvent();

            EmitSignal(SignalName.MenuRequested, click.GlobalPosition);
        }
    }

    private void SetRing()
    {
        Ring.State = _isDead ? PortraitRingState.Dead : _isLeader ? PortraitRingState.Leader : PortraitRingState.Normal;
    }
}
