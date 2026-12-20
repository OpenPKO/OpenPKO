using System.Linq;
using Godot;
using Top.Client.UI;

namespace Top.Client.EngineTests.Test.UI;

public static class DropdownExtensions
{
    public static void Choose(this Dropdown dropdown, string text)
    {
        dropdown.EmitSignal(BaseButton.SignalName.Pressed);
        dropdown.MenuItems.GetChildren().OfType<Button>().Single(item => item.Text == text)
            .EmitSignal(BaseButton.SignalName.Pressed);
    }

    public static string[] EnabledItemTexts(this Dropdown dropdown)
    {
        return dropdown.MenuItems.GetChildren().OfType<Button>().Where(item => !item.Disabled)
            .Select(item => item.Text).ToArray();
    }

    public static string[] ItemTexts(this Dropdown dropdown)
    {
        return dropdown.MenuItems.GetChildren().OfType<Button>().Select(item => item.Text).ToArray();
    }
}
