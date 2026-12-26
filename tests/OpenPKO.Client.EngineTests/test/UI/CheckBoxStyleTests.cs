using GdUnit4;
using Godot;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class CheckBoxStyleTests
{
    private static readonly StringName CheckBoxType = "CheckBox";

    [TestCase("unchecked")]
    [TestCase("unchecked_disabled")]
    public void An_unchecked_box_draws_a_border_around_an_empty_middle(string iconName)
    {
        var icon = IconOf(iconName);

        AssertThat(icon.GetPixel(1, 8).A).IsGreater(0.3f);
        AssertThat(icon.GetPixel(8, 1).A).IsGreater(0.3f);
        AssertThat(icon.GetPixel(8, 8).A).IsEqual(0f);
    }

    [TestCase("checked")]
    [TestCase("checked_disabled")]
    public void A_checked_box_is_filled_around_an_open_mark(string iconName)
    {
        var icon = IconOf(iconName);

        AssertThat(icon.GetPixel(3, 12).A).IsGreater(0.3f);
        AssertThat(icon.GetPixel(9, 7).A).IsLess(0.1f);
    }

    [TestCase]
    public void A_disabled_box_is_fainter_than_an_enabled_box()
    {
        AssertThat(IconOf("unchecked_disabled").GetPixel(1, 8).A).IsLess(IconOf("unchecked").GetPixel(1, 8).A);
        AssertThat(IconOf("checked_disabled").GetPixel(3, 12).A).IsLess(IconOf("checked").GetPixel(3, 12).A);
    }

    private static Image IconOf(string iconName)
    {
        return TestTheme.Navy.GetIcon(iconName, CheckBoxType).GetImage();
    }
}
