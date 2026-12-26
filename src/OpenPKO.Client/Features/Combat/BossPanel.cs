using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Combat;

public partial class BossPanel : VBoxContainer
{
    private const string LevelKey = "hud.level";

    private static readonly StringName FontColorName = "font_color";

    private Localizer _localizer = null!;

    private Character? _boss;

    private int _playerLevel;

    private StringName _nameColor = MapWindowStyle.LevelEvenName;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public HpBar Bar { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        _localizer.Bind(LevelLabel, Label.PropertyName.Text, LevelKey, ReadLevelArguments);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            OverrideNameColor();
        }
    }

    public override void _ExitTree()
    {
        SetBoss(null);
    }

    public void SetPlayer(CharacterState player)
    {
        if (player.Level == _playerLevel)
        {
            return;
        }

        _playerLevel = player.Level;

        if (_boss != null)
        {
            UpdateControls(_boss);
        }
    }

    public void SetBoss(Character? boss)
    {
        if (boss == _boss)
        {
            return;
        }

        if (_boss != null)
        {
            _boss.StateChanged -= UpdateControls;
        }

        _boss = boss;

        if (boss == null)
        {
            Hide();

            return;
        }

        boss.StateChanged += UpdateControls;

        UpdateControls(boss);
        Bar.ResetTrail();
        Show();
    }

    private void UpdateControls(Character boss)
    {
        if (boss != _boss)
        {
            return;
        }

        var state = boss.State;
        var maxHp = Mathf.Max(state.MaxHp, 0);

        NameLabel.Text = state.Name;
        _localizer.Refresh(LevelLabel);
        Bar.UpdateAmount(Mathf.Clamp(state.Hp, 0, maxHp), maxHp);

        _nameColor = MapWindowStyle.SelectLevelColorName(Nameplate.SelectLevelColor(state.Level - _playerLevel));

        OverrideNameColor();
    }

    private Dictionary<string, object> ReadLevelArguments()
    {
        return new Dictionary<string, object> { ["level"] = _boss?.State.Level ?? 0 };
    }

    private void OverrideNameColor()
    {
        NameLabel.AddThemeColorOverride(FontColorName, NameLabel.GetThemeColor(_nameColor, BossPanelStyle.Name));
    }
}
