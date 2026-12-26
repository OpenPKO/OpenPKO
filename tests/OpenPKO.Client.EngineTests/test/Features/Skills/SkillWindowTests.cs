using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.EngineTests.Test.Features.Inventory;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Skills;

[TestSuite]
[RequireGodotRuntime]
public class SkillWindowTests
{
    private const string WindowPath = "res://Features/Skills/SkillWindow.tscn";

    private const string IconPath = "textures/icons/9011003201.png";

    private const int Job = 4;

    private const int OtherJob = 9;

    private const int StrikeId = 101;

    private const int VigorId = 102;

    private const int MasteredId = 103;

    private const int LockedId = 104;

    private const int OtherJobId = 105;

    private const int HiddenId = 106;

    private const int WoodcuttingId = 201;

    private const int FishingId = 202;

    private const int CannonId = 301;

    private const int CraftingId = 203;

    private const int UnknownId = 999;

    private static readonly SkillTable Skills = new(
    [
        Skill(StrikeId, "Strike", SkillCategory.Fight, SkillType.Active),
        Skill(VigorId, "Vigor", SkillCategory.Fight, SkillType.Passive),
        Skill(MasteredId, "Mastered", SkillCategory.Fight, SkillType.Active),
        Skill(LockedId, "Locked", SkillCategory.Fight, SkillType.Active, isPlayerUpgradable: false),
        Skill(OtherJobId, "Other Job", SkillCategory.Fight, SkillType.Active, requiredJobIds: [OtherJob]),
        Skill(HiddenId, "Hidden", SkillCategory.Fight, SkillType.Default, iconPath: null),
        Skill(WoodcuttingId, "Woodcutting", SkillCategory.LandLife, SkillType.Default),
        Skill(FishingId, "Fishing", SkillCategory.SeaLife, SkillType.Default),
        Skill(CraftingId, "Crafting", SkillCategory.LandLife, SkillType.Default, showsAsUsable: true),
        Skill(CannonId, "Cannon Mastery", SkillCategory.Sail, SkillType.Passive),
    ]);

    [TestCase]
    public void The_fight_tab_lists_the_fight_skills_with_an_icon_and_the_skill_points()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.Show();

        AssertThat(window.FightTab.ButtonPressed).IsTrue();
        AssertThat(window.PointsHeader.Visible).IsTrue();
        AssertThat(window.PointsCount.Text).IsEqual("3");
        AssertThat(ShownNames(window)).ContainsExactly("Strike", "Vigor", "Mastered", "Locked", "Other Job");
        AssertThat(ShownLevels(window)).ContainsExactly("LV 8 · SP 48", "LV 6 · Passive", "LV 10 · SP 30",
            "LV 2 · SP 12", "LV 1 · SP 5");
    }

    [TestCase]
    public void The_upgrade_button_shows_below_the_top_level_and_max_shows_at_the_top_level()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.Show();

        AssertThat(ShownRows(window).Select(row => row.UpgradeButton.Visible))
            .ContainsExactly(true, true, false, false, false);
        AssertThat(ShownRows(window).Select(row => row.MaxLabel.Visible))
            .ContainsExactly(false, false, true, false, false);
    }

    [TestCase]
    public void A_tab_with_no_points_shows_no_upgrade_button_but_shows_max()
    {
        var window = AddWindow(points: 0, lifePoints: 0);

        window.Show();

        AssertThat(ShownRows(window).Select(row => row.UpgradeButton.Visible)).ContainsExactly(false, false, false,
            false, false);
        AssertThat(ShownRows(window).Select(row => row.MaxLabel.Visible)).ContainsExactly(false, false, true, false,
            false);
    }

    [TestCase]
    public void The_life_tab_lists_the_land_and_sea_life_skills_with_the_life_skill_points()
    {
        var window = AddWindow(points: 3, lifePoints: 2);

        window.Show();
        Press(window.LifeTab);

        AssertThat(window.PointsHeader.Visible).IsTrue();
        AssertThat(window.PointsCount.Text).IsEqual("2");
        AssertThat(ShownNames(window)).ContainsExactly("Woodcutting", "Fishing", "Crafting");
        AssertThat(ShownLevels(window)).ContainsExactly("LV 3", "LV 1", "LV 1");
        AssertThat(ShownRows(window).Select(row => row.UpgradeButton.Visible)).ContainsExactly(true, true, true);
    }

    [TestCase]
    public void The_sail_tab_has_no_points_no_upgrade_button_and_no_max()
    {
        var window = AddWindow(points: 3, lifePoints: 2);

        window.Show();
        Press(window.SailTab);

        AssertThat(window.PointsHeader.Visible).IsFalse();
        AssertThat(ShownNames(window)).ContainsExactly("Cannon Mastery");
        AssertThat(ShownRows(window).Single().UpgradeButton.Visible).IsFalse();
        AssertThat(ShownRows(window).Single().MaxLabel.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_window_has_the_same_size_on_all_tabs()
    {
        var window = AddWindow(points: 3, lifePoints: 2);

        window.Show();
        await Settle();

        var fightSize = window.Size;

        Press(window.SailTab);
        await Settle();

        AssertThat(window.Size).IsEqual(fightSize);
        AssertThat(window.Size.X).IsEqual(360f);
    }

    [TestCase]
    public void The_window_opens_on_its_last_tab()
    {
        var window = AddWindow(points: 3, lifePoints: 2);

        window.Show();
        Press(window.SailTab);
        window.Hide();
        window.Show();

        AssertThat(window.SailTab.ButtonPressed).IsTrue();
        AssertThat(ShownNames(window)).ContainsExactly("Cannon Mastery");
    }

    [TestCase]
    public void A_click_on_the_upgrade_button_asks_for_one_upgrade_of_its_skill()
    {
        var window = AddWindow(points: 3, lifePoints: 0);
        var requested = new List<int>();

        window.SkillUpgradeRequested += requested.Add;
        window.Show();
        ShownRows(window)[1].UpgradeButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(requested).ContainsExactly(VigorId);
    }

    [TestCase]
    public void A_new_level_in_the_skill_bag_changes_the_row()
    {
        var bag = BuildBag();
        var window = AddWindow(points: 3, lifePoints: 0, bag);

        window.Show();
        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Modify, 0,
            [BagSkillAt(StrikeId, 10, spCost: 60)]));

        AssertThat(ShownLevels(window)[0]).IsEqual("LV 10 · SP 60");
        AssertThat(ShownRows(window)[0].UpgradeButton.Visible).IsFalse();
        AssertThat(ShownRows(window)[0].MaxLabel.Visible).IsTrue();
    }

    [TestCase]
    public void New_skill_points_show_the_upgrade_buttons()
    {
        var window = AddWindow(points: 0, lifePoints: 0);

        window.Show();
        window.SetPlayer(Player(points: 1, lifePoints: 0));

        AssertThat(window.PointsCount.Text).IsEqual("1");
        AssertThat(ShownRows(window)[0].UpgradeButton.Visible).IsTrue();
    }

    [TestCase]
    public void The_pointer_on_the_upgrade_button_gives_the_row_the_hover_background()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.Show();

        var row = ShownRows(window)[0];

        row.UpgradeButton.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(row.ThemeTypeVariation).IsEqual(SkillRowStyle.HoveredRow);

        row.UpgradeButton.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(row.ThemeTypeVariation).IsEqual(SkillRowStyle.Row);
    }

    [TestCase]
    public void The_pointer_on_a_row_shows_the_skill_tooltip_until_the_pointer_or_the_window_goes()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.IsOnShip = true;
        window.Show();

        var row = ShownRows(window)[0];

        row.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(window.Tooltip.Visible).IsTrue();
        AssertThat(window.Tooltip.NameLabel.Text).IsEqual("Strike");
        AssertThat(window.Tooltip.LevelLabel.Text).IsEqual("LV 8 / 10");
        AssertThat(window.Tooltip.CategoryLabel.ThemeTypeVariation)
            .IsEqual(OpenPKO.Client.Features.Inventory.Tooltip.ItemTooltipStyle.UnmetRequirementTypeLine);

        row.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(window.Tooltip.Visible).IsFalse();

        row.EmitSignal(Control.SignalName.MouseEntered);
        window.Hide();

        AssertThat(window.Tooltip.Visible).IsFalse();
    }

    [TestCase]
    public async Task An_inactive_skill_has_a_grey_icon_and_a_tertiary_name_unless_it_shows_as_usable()
    {
        var bag = BuildBag();
        var window = AddWindow(points: 3, lifePoints: 2, bag);

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Modify, 0,
            [BagSkillAt(StrikeId, 8, spCost: 48, isActive: false), BagSkillAt(CraftingId, 1, isActive: false)]));
        window.Show();
        await Settle();

        var strike = ShownRows(window)[0];
        var disabled = TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.ItemCellIconDisabled);

        AssertThat(strike.NameLabel.ThemeTypeVariation).IsEqual(SkillRowStyle.DisabledName);
        AssertThat(strike.IconCell.Icon.SelfModulate).IsEqual(disabled);

        Press(window.LifeTab);

        var crafting = ShownRows(window)[2];

        AssertThat(crafting.NameLabel.ThemeTypeVariation).IsEqual(SkillRowStyle.Name);
        AssertThat(crafting.IconCell.Icon.SelfModulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task A_dragged_skill_fades_its_source_icon_until_the_drag_ends()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.Show();
        await Settle();

        var row = ShownRows(window)[0];
        var viewport = window.GetViewport();
        var start = row.IconCell.GetGlobalRect().GetCenter();
        var end = start + new Vector2(0, 80);

        await PushMouse(viewport, new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = true, Position = start, GlobalPosition = start,
        });
        await PushMouse(viewport, new InputEventMouseMotion
        {
            Position = end, GlobalPosition = end, Relative = end - start, ButtonMask = MouseButtonMask.Left,
        });

        AssertThat(viewport.GuiIsDragging()).IsTrue();
        AssertThat(row.IconCell.Icon.Modulate).IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.ItemCellTintFaded));

        await PushMouse(viewport, new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = false, Position = end, GlobalPosition = end,
        });

        AssertThat(viewport.GuiIsDragging()).IsFalse();
        AssertThat(row.IconCell.Icon.Modulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task The_skill_art_fills_its_icon_cell()
    {
        var window = AddWindow(points: 3, lifePoints: 0);

        window.Show();
        await Settle();

        var cell = ShownRows(window)[0].IconCell;

        AssertThat(cell.Icon.Texture).IsNotNull();
        AssertThat(cell.Icon.Size).IsEqual(new Vector2(44, 44));
        AssertThat(cell.Size).IsEqual(new Vector2(44, 44));
        AssertThat(ShownRows(window)[0].Size.Y).IsEqual(52f);
    }

    [TestCase]
    public async Task The_window_in_every_state_adds_no_theme_override_other_than_spacing()
    {
        var bag = BuildBag();
        var window = AddWindow(points: 3, lifePoints: 2, bag);
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(window);

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Modify, 0,
            [BagSkillAt(StrikeId, 8, spCost: 48, isActive: false)]));
        window.Show();
        ShownRows(window)[0].UpgradeButton.EmitSignal(Control.SignalName.MouseEntered);
        Press(window.LifeTab);
        Press(window.SailTab);
        await Settle();

        var added = ThemeOverrides.BelowExceptSpacing(window).Except(sceneOverrides).ToList();

        AssertThat(added).OverrideFailureMessage($"The window adds {string.Join(", ", added)}").IsEmpty();
    }

    private static async Task PushMouse(Viewport viewport, InputEvent received)
    {
        viewport.PushInput(received, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static void Press(Button tab)
    {
        tab.ButtonPressed = true;
        tab.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static List<SkillRow> ShownRows(SkillWindow window)
    {
        return window.Rows.GetChildren().OfType<SkillRow>().Where(row => row.Visible).ToList();
    }

    private static List<string> ShownNames(SkillWindow window)
    {
        return ShownRows(window).Select(row => row.NameLabel.Text).ToList();
    }

    private static List<string> ShownLevels(SkillWindow window)
    {
        return ShownRows(window).Select(row => row.LevelLabel.Text).ToList();
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < 4; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static SkillBag BuildBag()
    {
        var bag = new SkillBag();

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Initial, 0,
        [
            BagSkillAt(StrikeId, 8, spCost: 48),
            BagSkillAt(WoodcuttingId, 3),
            BagSkillAt(VigorId, 6),
            BagSkillAt(UnknownId, 1),
            BagSkillAt(MasteredId, 10, spCost: 30),
            BagSkillAt(HiddenId, 1),
            BagSkillAt(CannonId, 2),
            BagSkillAt(LockedId, 2, spCost: 12),
            BagSkillAt(FishingId, 1),
            BagSkillAt(OtherJobId, 1, spCost: 5),
            BagSkillAt(CraftingId, 1),
        ]));

        return bag;
    }

    private static BagSkill BagSkillAt(int skillId, int level, int spCost = 0, bool isActive = true)
    {
        return new BagSkill(skillId, isActive, level, spCost, 0, 0, 0f, CastArea.None);
    }

    private static SkillEntry Skill(int id, string name, SkillCategory category, SkillType type,
        bool isPlayerUpgradable = true, int[]? requiredJobIds = null, string? iconPath = IconPath,
        bool showsAsUsable = false)
    {
        return new SkillEntry
        {
            Id = id, Name = name, IconPath = iconPath!, Category = category, Type = type, MaxLevel = 10,
            IsPlayerUpgradable = isPlayerUpgradable, RequiredJobIds = requiredJobIds ?? [],
            ShowsAsUsable = showsAsUsable,
        };
    }

    private static CharacterState Player(int points, int lifePoints)
    {
        return new CharacterState(1, CharacterControlType.Player, 1, "Sailor", System.Numerics.Vector2.Zero, 0, 0, 0,
            0, string.Empty, string.Empty, 0, 30, 100, 100, 100, 100, Job, 0, 0, 0, 0, 4.8f, null, null, 0,
            string.Empty) { SkillPoints = points, LifeSkillPoints = lifePoints };
    }

    private static SkillWindow AddWindow(int points, int lifePoints, SkillBag? bag = null)
    {
        var window = GD.Load<PackedScene>(WindowPath).Instantiate<SkillWindow>();

        window.Theme = TestTheme.Navy;
        window.Hide();
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(window);
        window.Setup(Skills, bag ?? BuildBag(), TestContent.ServerContent.TextureCache, new Localizer("en"));
        window.SetPlayer(Player(points, lifePoints));

        return AutoFree(window)!;
    }
}
