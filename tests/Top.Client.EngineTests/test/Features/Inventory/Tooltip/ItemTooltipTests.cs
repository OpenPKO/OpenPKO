using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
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
        TypeLine: "Sword",
        Text: "A blade that burns with a cold blue flame and never needs a whetstone.",
        ItemTypes: ["Sword", "Greatsword", "Dagger"],
        GemLevels: [new ItemGemLevel(1, "+1 Strength", false), new ItemGemLevel(2, "+2 Strength", true)],
        Rows:
        [
            new ItemRow("Attack", "120", ItemRowKind.Stat),
            new ItemRow("Durability", "3 / 100", ItemRowKind.WornStat),
            new ItemRow("Requires level", "30", ItemRowKind.Requirement),
            new ItemRow("Requires class", "Champion", ItemRowKind.UnmetRequirement),
            new ItemRow("Strength", "+5", ItemRowKind.Bonus),
            new ItemRow("Stamina", "10 / 10", ItemRowKind.Stamina),
            new ItemRow("Growth", "5 / 10", ItemRowKind.Growth),
            new ItemRow("Growth", "10 / 10", ItemRowKind.FullGrowth)
        ],
        Sockets: [new ItemSocket("Gem of Rage", GemColor, "+2 Strength"), null],
        Restrictions: ItemRestrictions.Trade | ItemRestrictions.Throw | ItemRestrictions.Delete,
        Stack: "1 / 1",
        TradeValue: 1500,
        IsLocked: true,
        Expiry: new ItemExpiry("Last day", ItemExpiryStage.LastDay));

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

        AssertThat(FindLabel(tooltip, "Requires class").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ItemTooltipTextError));
        AssertThat(FindLabel(tooltip, "Stamina").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.FairyStamina));
        AssertThat(FindLabel(tooltip, "Last day").GetThemeColor("font_color"))
            .IsEqual(loaded.Theme.Get(ThemeRegistry.ItemTooltipTextWarning));
    }

    [TestCase]
    public async Task A_socket_shows_the_gem_name_in_the_colour_of_the_gem_from_the_data_table()
    {
        var tooltip = CreateTooltip(await LoadNavy());

        tooltip.ShowItem(FullDescription);

        AssertThat(FindLabel(tooltip, "Gem of Rage").SelfModulate).IsEqual(GemColor);
    }

    private static async Task<LoadedTheme> LoadNavy()
    {
        return (await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId))!;
    }

    private static ItemTooltip CreateTooltip(LoadedTheme loaded)
    {
        var tooltip = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ItemTooltip>())!;

        tooltip.Theme = ThemeLibrary.Compose(loaded, StyleCatalog.Builders);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(tooltip);

        return tooltip;
    }

    private static Label FindLabel(Node root, string text)
    {
        return ThemeOverrides.Descendants(root).OfType<Label>().First(label => label.Text == text);
    }
}
