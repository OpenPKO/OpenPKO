using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.UI.Buttons;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Theming;

[TestSuite]
[RequireGodotRuntime]
public class ThemeComposerTests
{
    private const float BorderAntiAliasingSize = 0.5f;

    private const float DefaultAntiAliasingSize = 1f;

    private static readonly StringName NormalName = "normal";

    [TestCase]
    public void Every_box_with_a_border_draws_its_edge_with_a_half_pixel_anti_aliasing()
    {
        var theme = TestTheme.Navy;
        var bordered = theme.GetStyleboxTypeList()
            .SelectMany(type => theme.GetStyleboxList(type).Select(name => theme.GetStylebox(name, type)))
            .OfType<StyleBoxFlat>()
            .Where(HasBorder)
            .ToList();

        AssertThat(bordered).IsNotEmpty();
        AssertThat(bordered.Select(box => box.AntiAliasingSize).Distinct())
            .ContainsExactly(BorderAntiAliasingSize);
    }

    [TestCase]
    public void A_box_with_no_border_keeps_the_default_anti_aliasing()
    {
        var box = (StyleBoxFlat)TestTheme.Navy.GetStylebox(NormalName, ButtonStyle.Primary);

        AssertThat(HasBorder(box)).IsFalse();
        AssertThat(box.AntiAliasingSize).IsEqual(DefaultAntiAliasingSize);
    }

    private static bool HasBorder(StyleBoxFlat box)
    {
        return box.BorderWidthLeft > 0 || box.BorderWidthTop > 0 || box.BorderWidthRight > 0
               || box.BorderWidthBottom > 0;
    }
}
