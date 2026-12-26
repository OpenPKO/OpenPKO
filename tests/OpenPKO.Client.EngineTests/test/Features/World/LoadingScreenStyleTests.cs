using GdUnit4;
using OpenPKO.Client.Features.World;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.World;

[TestSuite]
[RequireGodotRuntime]
public class LoadingScreenStyleTests
{
    [TestCase]
    public void Each_base_loading_label_is_a_complete_label()
    {
        var theme = TestTheme.Navy;
        var labels = new[]
        {
            LoadingScreenStyle.Title, LoadingScreenStyle.StageWord, LoadingScreenStyle.Tip,
            GameMenuStyle.ConfirmTitle, GameMenuStyle.ConfirmText
        };

        foreach (var label in labels)
        {
            AssertThat(theme.HasColor("font_color", label)).OverrideFailureMessage($"{label} has no color").IsTrue();
            AssertThat(theme.HasFont("font", label)).OverrideFailureMessage($"{label} has no font").IsTrue();
            AssertThat(theme.HasFontSize("font_size", label))
                .OverrideFailureMessage($"{label} has no font size")
                .IsTrue();
        }
    }
}
