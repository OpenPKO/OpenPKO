using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Maps.Views;

[TestSuite]
[RequireGodotRuntime]
public class MinimapTests
{
    private const string MinimapPath = "res://Features/Maps/Views/Minimap.tscn";

    private const float CapHeight = 0.7f;

    private const float NInkCentre = 0.2535f;

    private const float HalfPixel = 0.5f;

    [TestCase]
    public async Task The_north_letter_has_the_centre_of_its_outline_on_the_centre_of_the_north_mark()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var minimap = GD.Load<PackedScene>(MinimapPath).Instantiate<Minimap>();

        minimap.Theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(minimap);
        AutoFree(minimap);

        var font = minimap.NorthText.GetThemeFont("font");
        var fontSize = minimap.NorthText.GetThemeFontSize("font_size");
        var centre = minimap.North.Size / 2f;
        var baseline = minimap.NorthText.Position.Y + font.GetAscent(fontSize);

        AssertThat(baseline - (CapHeight * fontSize / 2f)).IsBetween(centre.Y - HalfPixel, centre.Y + HalfPixel);
        AssertThat(minimap.NorthText.Position.X + (NInkCentre * fontSize))
            .IsBetween(centre.X - HalfPixel, centre.X + HalfPixel);
    }
}
