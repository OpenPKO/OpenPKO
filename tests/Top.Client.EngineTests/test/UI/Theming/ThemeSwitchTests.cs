using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.UI.Localization;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Messages.Play.Data;
using Top.Client.UI.Buttons;
using Top.Client.UI.Theming;
using Top.Content;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI.Theming;

[TestSuite]
[RequireGodotRuntime]
public class ThemeSwitchTests
{
    private const string FirstPartyFolder = "res://UI/Theming/Themes";

    private const string ContrastId = "test:contrast";

    private const string BrokenId = "test:broken";

    private const int DefaultFontSize = 14;

    private static readonly Color ContrastColor = Color.FromHtml("#ff00ff");

    private ActiveTheme _activeTheme = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task StartNavy()
    {
        _activeTheme = new ActiveTheme(new ThemeLibrary(await CreateSource()), StyleCatalog.Builders);

        _activeTheme.Start(ThemeLibrary.NavyId);
    }

    [AfterTest]
    public async Task RestoreNavy()
    {
        await _activeTheme.Select(ThemeLibrary.NavyId);
    }

    [TestCase]
    public async Task A_switch_changes_what_a_control_shows()
    {
        var button = AutoFree(new Button { ThemeTypeVariation = ButtonStyle.Primary })!;

        Tree.Root.AddChild(button);

        await WaitForFrame();

        var navyAccent = _activeTheme.Context!.Get(ThemeRegistry.AccentNormal);

        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor).IsEqual(navyAccent);

        await _activeTheme.Select(ContrastId);
        await WaitForFrame();

        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor).IsEqual(ContrastColor);
        AssertThat(button.GetThemeColor("font_color")).IsEqual(ContrastColor);
    }

    [TestCase]
    public async Task A_switch_changes_what_a_nameplate_shows()
    {
        var nameplate = AddNameplate();
        var navy = _activeTheme.Context!;

        AssertThat(nameplate.NameLabel.Modulate).IsEqual(navy.Get(ThemeRegistry.WorldText));
        AssertThat(nameplate.HealthFill.Modulate).IsEqual(navy.Get(ThemeRegistry.HealthHigh));

        await _activeTheme.Select(ContrastId);

        AssertThat(nameplate.NameLabel.Modulate).IsEqual(ContrastColor);
        AssertThat(nameplate.NameLabel.OutlineModulate).IsEqual(ContrastColor);
        AssertThat(nameplate.GuildLabel.Modulate).IsEqual(ContrastColor);
        AssertThat(nameplate.HealthBar.Modulate).IsEqual(ContrastColor);
        AssertThat(nameplate.HealthFill.Modulate).IsEqual(ContrastColor);
        AssertThat(nameplate.HealthLabel.Modulate).IsEqual(ContrastColor);
        AssertThat(nameplate.NameLabel.Font)
            .IsEqual(_activeTheme.Context!.Get(ThemeRegistry.World, FontWeight.Regular));
    }

    [TestCase]
    public async Task A_switch_sets_the_default_font_font_size_and_base_scale()
    {
        var project = ThemeDB.GetProjectTheme();

        project.DefaultFontSize = DefaultFontSize + 1;
        project.DefaultBaseScale = 2f;

        await _activeTheme.Select(ContrastId);

        AssertThat(project.DefaultFont).IsEqual(_activeTheme.Context!.Get(ThemeRegistry.Body, FontWeight.Regular));
        AssertThat(project.DefaultFontSize).IsEqual(DefaultFontSize);
        AssertThat(project.DefaultBaseScale).IsEqual(0f);
    }

    [TestCase]
    public void A_selected_theme_that_loads_starts_with_no_notice()
    {
        var notice = _activeTheme.Start(ContrastId);

        AssertThat(notice).IsNull();
        AssertThat(_activeTheme.Id).IsEqual(ContrastId);
    }

    [TestCase]
    public void A_missing_selected_theme_starts_navy_with_a_notice()
    {
        using var log = new CaptureLog();

        var notice = _activeTheme.Start("test:missing");

        AssertThat(notice).IsNotNull();
        AssertThat(_activeTheme.Id).IsEqual(ThemeLibrary.NavyId);
    }

    [TestCase]
    public void A_broken_selected_theme_starts_navy_with_a_notice()
    {
        using var log = new CaptureLog();

        var notice = _activeTheme.Start(BrokenId);

        AssertThat(notice).IsNotNull();
        AssertThat(_activeTheme.Id).IsEqual(ThemeLibrary.NavyId);
    }

    private static async Task<MemoryContentSource> CreateSource()
    {
        var firstParty = new FolderContentSource(ProjectSettings.GlobalizePath(FirstPartyFolder));
        var source = new MemoryContentSource();

        foreach (var path in firstParty.List(""))
        {
            source.Add(path, await firstParty.Read(path));
        }

        var colors = new JsonObject();

        foreach (var key in ThemeRegistry.All.OfType<ColorKey>())
        {
            colors[key.Name] = "#" + ContrastColor.ToHtml();
        }

        AddTheme(source, "contrast", new JsonObject
        {
            ["id"] = ContrastId, ["name"] = "Contrast", ["extends"] = "top:base", ["colors"] = colors
        });

        AddTheme(source, "broken", new JsonObject { ["id"] = BrokenId, ["name"] = "Broken", ["extends"] = "top:base" });

        return source;
    }

    private static void AddTheme(MemoryContentSource source, string folder, JsonObject theme)
    {
        source.Add($"{folder}/theme.json", Encoding.UTF8.GetBytes(theme.ToJsonString()));
    }

    private static async Task WaitForFrame()
    {
        await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    }

    private Nameplate AddNameplate()
    {
        var camera = AutoFree(new Camera3D())!;
        var nameplate = AutoFree(GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn").Instantiate<Nameplate>())!;
        var character = new CharacterState(1, CharacterControlType.Player, 1, "Tester", System.Numerics.Vector2.Zero, 0,
            0, 0, 0, "Guild", string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null);

        Tree.Root.AddChild(camera);

        nameplate.Setup(camera, new InputGate(), _activeTheme, new Localizer("en"), character, character);

        Tree.Root.AddChild(nameplate);

        return nameplate;
    }
}
