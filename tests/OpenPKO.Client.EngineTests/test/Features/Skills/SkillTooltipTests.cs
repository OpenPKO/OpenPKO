using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.EngineTests.Test.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Skills;

[TestSuite]
[RequireGodotRuntime]
public class SkillTooltipTests
{
    private const string TooltipPath = "res://Features/Skills/SkillTooltip.tscn";

    private const int Job = 4;

    private const int OtherJob = 9;

    private static readonly Rect2 Cell = new(100, 100, 44, 44);

    [TestCase(SkillCategory.LandLife, SkillType.Default, false, false, "Lifeskill (Land)", false)]
    [TestCase(SkillCategory.LandLife, SkillType.Default, false, true, "Lifeskill (Land)", true)]
    [TestCase(SkillCategory.Fight, SkillType.Active, false, false, "Land Battle", false)]
    [TestCase(SkillCategory.Fight, SkillType.Active, false, true, "Land Battle", true)]
    [TestCase(SkillCategory.Fight, SkillType.Active, true, false, "Sea Battle", true)]
    [TestCase(SkillCategory.Fight, SkillType.Active, true, true, "Sea Battle", false)]
    [TestCase(SkillCategory.Fight, SkillType.Passive, false, false, "Passive", false)]
    [TestCase(SkillCategory.Fight, SkillType.Passive, true, true, "Passive", false)]
    [TestCase(SkillCategory.Sail, SkillType.Passive, false, false, "Navigation", false)]
    [TestCase(SkillCategory.Sail, SkillType.Passive, false, true, "Navigation", false)]
    [TestCase(SkillCategory.SeaLife, SkillType.Default, false, false, "Sailing", true)]
    [TestCase(SkillCategory.SeaLife, SkillType.Default, false, true, "Sailing", false)]
    public void The_category_line_names_the_skill_kind_in_the_error_colour_in_the_wrong_form(
        SkillCategory category, SkillType type, bool isShipSkill, bool isOnShip, string text, bool isWrongForm)
    {
        var tooltip = AddTooltip();
        var entry = Skill(category, type);

        entry.IsShipSkill = isShipSkill;
        tooltip.ShowSkill(entry, BagSkillAt(3), Job, isOnShip, Cell);

        AssertThat(tooltip.CategoryLabel.Text).IsEqual(text);
        AssertThat(tooltip.CategoryLabel.ThemeTypeVariation)
            .IsEqual(isWrongForm ? ItemTooltipStyle.UnmetRequirementTypeLine : ItemTooltipStyle.TypeLine);
    }

    [TestCase]
    public void The_first_line_has_the_name_and_the_level_with_the_top_level_of_a_skill_the_job_can_upgrade()
    {
        var tooltip = AddTooltip();
        var otherJobSkill = Skill(SkillCategory.Fight, SkillType.Active);

        tooltip.ShowSkill(Skill(SkillCategory.Fight, SkillType.Active), BagSkillAt(3), Job, false, Cell);

        AssertThat(tooltip.NameLabel.Text).IsEqual("Healing Spring");
        AssertThat(tooltip.LevelLabel.Text).IsEqual("LV 3 / 10");

        otherJobSkill.RequiredJobIds = [OtherJob];
        tooltip.ShowSkill(otherJobSkill, BagSkillAt(3), Job, false, Cell);

        AssertThat(tooltip.LevelLabel.Text).IsEqual("LV 3");
    }

    [TestCase]
    public void An_active_skill_shows_the_values_of_its_level_and_hides_the_rows_with_0()
    {
        var tooltip = AddTooltip();
        var skill = BagSkillAt(3) with
        {
            SpCost = 36, Cooldown = 15f, Area = new CastArea(AreaShape.Circle) { Radius = 4f },
        };

        tooltip.ShowSkill(Skill(SkillCategory.Fight, SkillType.Active), skill, Job, false, Cell);

        AssertThat(Rows(tooltip)).ContainsExactly("SP 36", "Cooldown 15 s", "Range 6 m", "Area Circle 4 m");

        var other = BagSkillAt(3) with
        {
            EnduranceCost = 5, EnergyCost = 2, Cooldown = 1.5f,
            Area = new CastArea(AreaShape.Line) { Length = 8f, Width = 1f },
        };
        var entry = Skill(SkillCategory.Fight, SkillType.Active);

        entry.Target.Distance = 0f;
        tooltip.ShowSkill(entry, other, Job, false, Cell);

        AssertThat(Rows(tooltip)).ContainsExactly("Endurance 5", "Energy 2", "Cooldown 1.5 s",
            "Area Line 8 × 2 m");
    }

    [TestCase]
    public void A_passive_skill_shows_only_its_level()
    {
        var tooltip = AddTooltip();
        var skill = BagSkillAt(3) with { SpCost = 36, Cooldown = 15f };

        tooltip.ShowSkill(Skill(SkillCategory.Fight, SkillType.Passive), skill, Job, false, Cell);

        AssertThat(Rows(tooltip)).IsEmpty();
        AssertThat(tooltip.LevelLabel.Text).IsEqual("LV 3 / 10");
    }

    [TestCase]
    public void The_texts_of_the_skill_show_under_their_headings()
    {
        var tooltip = AddTooltip();

        tooltip.ShowSkill(Skill(SkillCategory.Fight, SkillType.Active), BagSkillAt(3), Job, false, Cell);

        AssertThat(Texts(tooltip)).ContainsExactly("Description", "Heals friends.", "Effect", "Recovery 2.2x.",
            "Consume", "Consumes 32 SP.");
    }

    [TestCase]
    public async Task The_tooltip_adds_no_theme_override_other_than_spacing()
    {
        var tooltip = AddTooltip();
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(tooltip);

        tooltip.ShowSkill(Skill(SkillCategory.Fight, SkillType.Active),
            BagSkillAt(3) with { SpCost = 36, Cooldown = 15f }, Job, true, Cell);
        await ISceneRunner.SyncProcessFrame;

        var added = ThemeOverrides.BelowExceptSpacing(tooltip).Except(sceneOverrides).ToList();

        AssertThat(tooltip.Visible).IsTrue();
        AssertThat(added).OverrideFailureMessage($"The tooltip adds {string.Join(", ", added)}").IsEmpty();
    }

    private static List<string> Rows(SkillTooltip tooltip)
    {
        return tooltip.Lines.GetChildren().OfType<HBoxContainer>().Where(row => row.Name != "NameRow")
            .Select(row => string.Join(" ", row.GetChildren().OfType<Label>().Select(label => label.Text)))
            .ToList();
    }

    private static List<string> Texts(SkillTooltip tooltip)
    {
        return tooltip.Lines.GetChildren().OfType<Label>().Where(label => label != tooltip.CategoryLabel)
            .Select(label => label.Text).ToList();
    }

    private static BagSkill BagSkillAt(int level)
    {
        return new BagSkill(1, true, level, 0, 0, 0, 0f, CastArea.None);
    }

    private static SkillEntry Skill(SkillCategory category, SkillType type)
    {
        return new SkillEntry
        {
            Id = 1, Name = "Healing Spring", Category = category, Type = type, MaxLevel = 10, IsPlayerUpgradable = true,
            Hint = new SkillHint
            {
                Description = "Heals friends.", Effect = "Recovery 2.2x.", Cost = "Consumes 32 SP.",
            },
            Target = new SkillTarget { Distance = 6f },
        };
    }

    private static SkillTooltip AddTooltip()
    {
        var tooltip = GD.Load<PackedScene>(TooltipPath).Instantiate<SkillTooltip>();

        tooltip.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(tooltip);
        tooltip.Setup(new Localizer("en"));

        return AutoFree(tooltip)!;
    }
}
