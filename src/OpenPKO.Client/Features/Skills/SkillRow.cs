using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public partial class SkillRow : PanelContainer
{
    private bool _isUpgradeHovered;

    [Export] public SkillIconCell IconCell { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Button UpgradeButton { get; set; } = null!;

    [Export] public Label MaxLabel { get; set; } = null!;

    public SkillEntry Entry { get; private set; } = null!;

    public BagSkill Skill { get; private set; } = null!;

    public override void _Ready()
    {
        UpgradeButton.MouseEntered += () => SetUpgradeHovered(true);
        UpgradeButton.MouseExited += () => SetUpgradeHovered(false);
    }

    public void SetSkill(SkillEntry entry, BagSkill skill, string level, bool canUpgrade, bool isAtTopLevel)
    {
        var isDisabled = SkillBag.IsDisabled(entry, skill);

        Entry = entry;
        Skill = skill;
        IconCell.SetIcon(entry.IconPath, isDisabled);
        NameLabel.Text = entry.Name;
        NameLabel.ThemeTypeVariation = isDisabled ? SkillRowStyle.DisabledName : SkillRowStyle.Name;
        LevelLabel.Text = level;
        UpgradeButton.Visible = canUpgrade;
        MaxLabel.Visible = isAtTopLevel;

        SetUpgradeHovered(_isUpgradeHovered && canUpgrade);
    }

    private void SetUpgradeHovered(bool isHovered)
    {
        _isUpgradeHovered = isHovered;
        ThemeTypeVariation = isHovered ? SkillRowStyle.HoveredRow : SkillRowStyle.Row;
    }
}
