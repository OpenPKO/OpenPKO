using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Characters.Portrait;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;

namespace OpenPKO.Client.Features.Hud;

public partial class PartyFrame : Control
{
    private uint _characterId;

    private int _level;

    private Localizer _localizer = null!;

    [Signal] public delegate void MenuRequestedEventHandler(uint characterId, Vector2 position);

    [Signal] public delegate void FollowRequestedEventHandler(uint characterId);

    [Signal] public delegate void ClickedEventHandler(uint characterId);

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public CharacterPortrait Portrait { get; set; } = null!;

    [Export] public HudNameLabel NameLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Label HpLabel { get; set; } = null!;

    [Export] public Label DeadLabel { get; set; } = null!;

    [Export] public HpBar HpBar { get; set; } = null!;

    [Export] public HudBar SpBar { get; set; } = null!;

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

    public void ShowMember(PartyMember member)
    {
        var vitals = member.Vitals;
        var maxHp = Math.Max(vitals?.MaxHp ?? 0, 0);
        var hp = Math.Clamp(vitals?.Hp ?? 0, 0, maxHp);
        var maxSp = Math.Max(vitals?.MaxSp ?? 0, 0);
        var sp = Math.Clamp(vitals?.Sp ?? 0, 0, maxSp);
        var isDead = vitals != null && hp == 0;

        _characterId = member.CharacterId;

        NameLabel.Text = member.Name;
        NameLabel.IsDead = isDead;

        LevelLabel.Visible = vitals != null;
        _level = vitals?.Level ?? 0;
        _localizer.Refresh(LevelLabel);

        HpLabel.Visible = vitals != null && !isDead;
        HpLabel.Text = string.Create(CultureInfo.InvariantCulture, $"{hp} / {maxHp}");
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

        HpBar.UpdateAmount(hp, maxHp);
        SpBar.UpdateAmount(isDead ? 0 : sp, maxSp);
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            AcceptEvent();

            EmitSignal(SignalName.MenuRequested, _characterId, click.GlobalPosition);
        }
        else if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } leftClick)
        {
            AcceptEvent();

            EmitSignal(leftClick.AltPressed ? SignalName.FollowRequested : SignalName.Clicked, _characterId);
        }
    }
}
