using GdUnit4;
using Godot;
using Top.Client.UI;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI;

[TestSuite]
[RequireGodotRuntime]
public class WindowFrameTests
{
    private const string ScenePath = "res://UI/WindowFrame.tscn";

    [TestCase]
    public void The_title_shows_in_the_title_bar()
    {
        var frame = AddFrame();

        frame.Title = "Inventory";

        AssertThat(frame.TitleLabel.Text).IsEqual("Inventory");
        AssertThat(frame.TitleBar.IsAncestorOf(frame.TitleLabel)).IsTrue();
    }

    [TestCase]
    public void A_frame_with_no_footer_actions_hides_its_footer()
    {
        var frame = AddFrame();

        AssertThat(frame.Footer.Visible).IsFalse();
    }

    [TestCase]
    public void A_frame_with_footer_actions_shows_its_footer()
    {
        var frame = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<WindowFrame>())!;

        frame.FooterActions.AddChild(new Button { Text = "Close" });
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(frame);

        AssertThat(frame.Footer.Visible).IsTrue();
    }

    private static WindowFrame AddFrame()
    {
        var frame = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<WindowFrame>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(frame);

        return frame;
    }
}
