using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.UI.Localization;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Inventory.Tooltip;

[TestSuite]
[RequireGodotRuntime]
public class ItemTooltipTests
{
    private const string ScenePath = "res://Features/Inventory/Tooltip/ItemTooltip.tscn";

    private static readonly Color GemColor = new(0xEB4E68FF);

    private static readonly ItemDescription FullDescription = new(
        Name: "Sword of Azure Flame",
        Rarity: 3,
        IsQuestItem: false,
        GemColor: null,
        Level: 30,
        ApparelSlotLine: null,
        TypeLine: "Sword",
        Text: "A blade that burns with a cold blue flame and never needs a whetstone.",
        ItemTypes: ["Sword", "Greatsword", "Dagger"],
        GemLevels:
        [
            new ItemGemLevel(1, [Row("inventory.stat.strength", "+1", ItemRowKind.Bonus)], false),
            new ItemGemLevel(2, [Row("inventory.stat.strength", "+2", ItemRowKind.Bonus)], true),
        ],
        Rows:
        [
            Row("inventory.row.attack", "120", ItemRowKind.Stat),
            Row("inventory.row.durability", "3 / 100", ItemRowKind.WornStat),
            Row("inventory.row.requires-level", "30", ItemRowKind.Requirement),
            Row("inventory.row.class", "Champion", ItemRowKind.UnmetRequirement),
            Row("inventory.stat.strength", "+5", ItemRowKind.Bonus),
            Row("inventory.row.stamina", "10 / 10", ItemRowKind.Stamina),
            Row("inventory.row.growth", "5 / 10", ItemRowKind.Growth),
            Row("inventory.row.growth", "10 / 10", ItemRowKind.FullGrowth)
        ],
        Sockets: [new ItemSocket(new LocalizedText("inventory.tooltip.socket-gem",
            new Dictionary<string, object> { ["level"] = 1, ["name"] = "Gem of Rage" }), GemColor,
            [Row("inventory.stat.strength", "+2", ItemRowKind.Bonus)]), null],
        Restrictions: ItemRestrictions.Trade | ItemRestrictions.Throw | ItemRestrictions.Delete,
        Stack: "1 / 1",
        TradeValue: 1500,
        IsLocked: true,
        Expiry: new ItemExpiry(new LocalizedText("inventory.tooltip.remaining-clock",
            new Dictionary<string, object> { ["clock"] = "03:04:05" }), ItemExpiryStage.LastDay));

    [TestCase]
    public async Task A_tooltip_with_every_section_adds_no_theme_override_other_than_spacing()
    {
        var tooltip = CreateTooltip(await LoadNavy());
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(tooltip);

        tooltip.ShowItem(FullDescription);

        var added = ThemeOverrides.BelowExceptSpacing(tooltip).Except(sceneOverrides).ToList();

        AssertThat(added).OverrideFailureMessage($"The tooltip adds {string.Join(", ", added)}").IsEmpty();
    }

    [TestCase]
    public async Task The_name_of_an_item_shows_the_colour_of_its_rarity()
    {
        var loaded = await LoadNavy();
        var tooltip = CreateTooltip(loaded);

        tooltip.ShowItem(FullDescription);

        AssertThat(tooltip.NameLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.RarityGreen));
        AssertThat(tooltip.NameLabel.SelfModulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task The_name_of_a_gem_shows_the_colour_of_the_gem_from_the_data_table()
    {
        var tooltip = CreateTooltip(await LoadNavy());

        tooltip.ShowItem(FullDescription with { Rarity = null, GemColor = GemColor });

        AssertThat(tooltip.NameLabel.GetThemeColor("font_color")).IsEqual(Colors.White);
        AssertThat(tooltip.NameLabel.SelfModulate).IsEqual(GemColor);
    }

    [TestCase]
    public async Task The_name_of_a_quest_item_shows_the_quest_item_colour()
    {
        var loaded = await LoadNavy();
        var tooltip = CreateTooltip(loaded);

        tooltip.ShowItem(FullDescription with { Rarity = null, IsQuestItem = true });

        AssertThat(tooltip.NameLabel.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.QuestItem));
    }

    [TestCase]
    public async Task The_gem_level_list_takes_the_colour_of_the_name()
    {
        var loaded = await LoadNavy();
        var tooltip = CreateTooltip(loaded);

        tooltip.ShowItem(FullDescription);

        var currentLevel = ThemeOverrides.Descendants(tooltip)
            .Single(control => control.ThemeTypeVariation == ItemTooltipStyle.CurrentGemLevel);

        AssertThat(currentLevel.SelfModulate).IsEqual(loaded.Theme.Get(ThemeRegistry.RarityGreen));
    }

    [TestCase]
    public async Task A_row_shows_the_colour_of_its_kind()
    {
        var loaded = await LoadNavy();
        var tooltip = CreateTooltip(loaded);

        tooltip.ShowItem(FullDescription);

        AssertThat(FindLabel(tooltip, "Class").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ItemTooltipTextError));
        AssertThat(FindLabel(tooltip, "Stamina").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.FairyStamina));
        AssertThat(FindLabel(tooltip, "03:04:05 remaining").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ItemTooltipTextWarning));
    }

    [TestCase]
    public async Task A_socket_shows_the_gem_name_in_the_colour_of_the_gem_from_the_data_table()
    {
        var tooltip = CreateTooltip(await LoadNavy());

        tooltip.ShowItem(FullDescription);

        AssertThat(FindLabel(tooltip, "Lv 1 Gem of Rage").SelfModulate).IsEqual(GemColor);
    }

    [TestCase]
    public async Task A_gem_bonus_shows_the_localized_stat_name_and_its_value()
    {
        var tooltip = CreateTooltip(await LoadNavy());

        tooltip.ShowItem(FullDescription);

        AssertThat(FindLabel(tooltip, "Strength +1")).IsNotNull();
        AssertThat(ThemeOverrides.Descendants(tooltip).OfType<Label>().Count(label => label.Text == "Strength +2"))
            .IsEqual(2);
    }

    private static async Task<LoadedTheme> LoadNavy()
    {
        return (await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId))!;
    }

    private static ItemTooltip CreateTooltip(LoadedTheme loaded)
    {
        var tooltip = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ItemTooltip>())!;

        tooltip.Setup(new Localizer("en"));
        tooltip.Theme = ThemeLibrary.Compose(loaded, StyleCatalog.Builders);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(tooltip);

        return tooltip;
    }

    private static ItemRow Row(string key, string value, ItemRowKind kind)
    {
        return new ItemRow(new LocalizedText(key), value, kind);
    }

    private static Label FindLabel(Node root, string text)
    {
        return ThemeOverrides.Descendants(root).OfType<Label>().First(label => label.Text == text);
    }
}
