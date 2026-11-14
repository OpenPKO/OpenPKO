using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Top.Client.Features.Characters.Portrait;
using Top.Client.Features.Party;
using Top.Client.Features.SkillStates;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;

namespace Top.Client.Features.Hud;

public partial class PartyFrame : Control
{
    private uint _characterId;

    private int _level;

    private Localizer _localizer = null!;

    [Signal] public delegate void MenuRequestedEventHandler(uint characterId, Vector2 position);

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public CharacterPortrait Portrait { get; set; } = null!;

    [Export] public HudNameLabel NameLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label HealthLabel { get; set; } = null!;

    [Export] public Label DeadLabel { get; set; } = null!;

    [Export] public HealthBar HealthBar { get; set; } = null!;

    [Export] public HudBar ManaBar { get; set; } = null!;

    [Export] public StateIconRow StateIcons { get; set; } = null!;

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable, ItemTable itemTable,
        TextureCache textureCache, Localizer localizer)
    {
        _localizer = localizer;

        StateIcons.Setup(textureCache, localizer);

        Portrait.Setup(characterTable, modelFactory, rigTable, itemTable);

        _localizer.Bind(LevelLabel, Label.PropertyName.Text, "hud.level",
            () => new Dictionary<string, object> { ["level"] = _level });
    }

    public void SetStates(IReadOnlyList<SkillState> states)
    {
        StateIcons.SetStates(StateIconOrder.SelectRowStates(states));
    }

    public void ShowMember(PartyRosterMember member)
    {
        var vitals = member.Vitals;
        var maxHealth = Math.Max(vitals?.MaxHealth ?? 0, 0);
        var health = Math.Clamp(vitals?.Health ?? 0, 0, maxHealth);
        var maxMana = Math.Max(vitals?.MaxMana ?? 0, 0);
        var mana = Math.Clamp(vitals?.Mana ?? 0, 0, maxMana);
        var isDead = vitals != null && health == 0;

        _characterId = member.CharacterId;

        NameLabel.Text = member.Name;
        NameLabel.IsDead = isDead;

        LevelLabel.Visible = vitals != null;
        _level = vitals?.Level ?? 0;
        _localizer.Refresh(LevelLabel);

        HealthLabel.Visible = vitals != null && !isDead;
        HealthLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{health} / {maxHealth}");
        DeadLabel.Visible = isDead;

        Ring.State = isDead
            ? PortraitRingState.Dead
            : member.IsLeader ? PortraitRingState.Leader : PortraitRingState.Normal;

        Portrait.Visible = vitals != null;

        if (vitals != null)
        {
            Portrait.ShowCharacter(vitals.TypeId, vitals.Look);
            Portrait.SetDead(isDead);
        }

        HealthBar.UpdateAmount(health, maxHealth);
        ManaBar.UpdateAmount(isDead ? 0 : mana, maxMana);
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            AcceptEvent();

            EmitSignal(SignalName.MenuRequested, _characterId, click.GlobalPosition);
        }
    }
}
