using System;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Characters.Portrait;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;

namespace OpenPKO.Client.Features.Hud;

public partial class PlayerFrame : Control
{
    private bool _isDead;

    private bool _isLeader;

    private Localizer _localizer = null!;

    [Signal] public delegate void MenuRequestedEventHandler(Vector2 position);

    [Signal] public delegate void ClickedEventHandler();

    [Export] public PortraitRing Ring { get; set; } = null!;

    [Export] public CharacterPortrait Portrait { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public HudNameLabel NameLabel { get; set; } = null!;

    [Export] public Label JobLabel { get; set; } = null!;

    [Export] public Control HpNumbers { get; set; } = null!;

    [Export] public Label HpLabel { get; set; } = null!;

    [Export] public Label MaxHpLabel { get; set; } = null!;

    [Export] public Label DeadLabel { get; set; } = null!;

    [Export] public HpBar HpBar { get; set; } = null!;

    [Export] public HudBar SpBar { get; set; } = null!;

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
        var maxHp = Math.Max(character.MaxHp, 0);
        var hp = Math.Clamp(character.Hp, 0, maxHp);
        var maxSp = Math.Max(character.MaxSp, 0);
        var sp = Math.Clamp(character.Sp, 0, maxSp);
        var isDead = hp == 0;

        LevelLabel.Text = character.Level.ToString(CultureInfo.InvariantCulture);
        NameLabel.Text = character.Name;
        JobLabel.Text = jobs.NameOf(character.Job);

        NameLabel.IsDead = isDead;

        _isDead = isDead;
        SetRing();

        Portrait.ShowCharacter(character.TypeId, character.Look);
        Portrait.SetDead(isDead);

        HpNumbers.Visible = !isDead;
        DeadLabel.Visible = isDead;
        HpLabel.Text = hp.ToString(CultureInfo.InvariantCulture);
        MaxHpLabel.Text = $" / {maxHp.ToString(CultureInfo.InvariantCulture)}";

        HpBar.UpdateAmount(hp, maxHp);
        SpBar.UpdateAmount(isDead ? 0 : sp, maxSp);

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
        else if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            AcceptEvent();

            EmitSignal(SignalName.Clicked);
        }
    }

    private void SetRing()
    {
        Ring.State = _isDead ? PortraitRingState.Dead : _isLeader ? PortraitRingState.Leader : PortraitRingState.Normal;
    }
}
