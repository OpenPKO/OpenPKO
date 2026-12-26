using GdUnit4;
using Godot;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Buttons;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.UI.Buttons;

[TestSuite]
[RequireGodotRuntime]
public class IconCaptionButtonTests
{
    private const string ScenePath = "res://UI/Buttons/IconCaptionButton.tscn";

    [TestCase]
    public void An_icon_caption_button_is_not_toggled_at_first()
    {
        var button = AddButton();

        AssertThat(button.IsToggled).IsFalse();
        AssertThat(button.ThemeTypeVariation).IsEqual(IconCaptionButtonStyle.Button);
    }

    [TestCase]
    public void A_toggled_icon_caption_button_uses_the_toggled_style()
    {
        var button = AddButton();

        button.IsToggled = true;

        AssertThat(button.ThemeTypeVariation).IsEqual(IconCaptionButtonStyle.ToggledButton);
    }

    [TestCase]
    public void An_icon_caption_button_that_is_no_longer_toggled_uses_the_plain_style_again()
    {
        var button = AddButton();

        button.IsToggled = true;
        button.IsToggled = false;

        AssertThat(button.ThemeTypeVariation).IsEqual(IconCaptionButtonStyle.Button);
    }

    [TestCase]
    public void Show_puts_the_icon_and_the_caption_on_the_labels()
    {
        var button = AddButton();

        button.SetCaption(new Localizer("en"), icon: "lock", captionKey: "inventory.lock.locked");

        AssertThat(button.IconLabel.Text).IsEqual("lock");
        AssertThat(button.Caption.Text).IsEqual("Locked");
    }

    private static IconCaptionButton AddButton()
    {
        var button = AutoFree(GD.Load<PackedScene>(ScenePath).Instantiate<IconCaptionButton>())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(button);

        return button;
    }
}
