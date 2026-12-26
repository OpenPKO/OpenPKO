using GdUnit4;
using Godot;
using OpenPKO.Client.Features.MainMenu.Lists;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.MainMenu.Lists;

[TestSuite]
[RequireGodotRuntime]
public class ConfirmListRowTests
{
    private const string ScenePath = "res://Features/MainMenu/Lists/ConfirmListRow.tscn";

    [TestCase]
    public void The_title_shows_in_the_list_row()
    {
        var row = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ConfirmListRow>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(row);

        AssertThat(row.Row.IsAncestorOf(row.TitleLabel)).IsTrue();
        AssertThat(row.InlineConfirmation.Visible).IsFalse();
    }
}
