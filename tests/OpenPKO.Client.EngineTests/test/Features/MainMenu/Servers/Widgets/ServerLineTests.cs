using GdUnit4;
using Godot;
using OpenPKO.Client.Features.MainMenu.Servers.Widgets;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.MainMenu.Servers.Widgets;

[TestSuite]
[RequireGodotRuntime]
public class ServerLineTests
{
    private const string ScenePath = "res://Features/MainMenu/Servers/Widgets/ServerLine.tscn";

    [TestCase]
    public void The_line_shows_the_server_and_hides_the_account_until_one_is_given()
    {
        var line = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ServerLine>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(line);
        line.ShowServer("Argent", "127.0.0.1:1973");

        AssertThat(line.Visible).IsTrue();
        AssertThat(line.ServerLabel.Text).IsEqual("Argent");
        AssertThat(line.AddressLabel.Text).IsEqual("127.0.0.1:1973");
        AssertThat(line.Separator.Visible).IsFalse();
        AssertThat(line.AccountLabel.Visible).IsFalse();
    }

    [TestCase]
    public void The_line_shows_the_account_after_the_separator()
    {
        var line = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<ServerLine>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(line);
        line.ShowAccount("godot");

        AssertThat(line.Separator.Visible).IsTrue();
        AssertThat(line.AccountLabel.Visible).IsTrue();
        AssertThat(line.AccountLabel.Text).IsEqual("godot");
    }
}
