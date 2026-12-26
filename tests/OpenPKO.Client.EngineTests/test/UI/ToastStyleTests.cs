using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.UI;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class ToastStyleTests
{
    [TestCase]
    public void The_content_margins_of_a_toast_are_spacing_steps()
    {
        var box = (StyleBoxFlat)TestTheme.Navy.GetStylebox("panel", ToastStyle.Toast);
        var margins = new[]
        {
            box.ContentMarginLeft, box.ContentMarginTop, box.ContentMarginRight, box.ContentMarginBottom
        };

        foreach (var margin in margins)
        {
            AssertThat(Spacing.Steps.Contains((int)margin)).OverrideFailureMessage($"{margin} is not a step").IsTrue();
        }
    }
}
