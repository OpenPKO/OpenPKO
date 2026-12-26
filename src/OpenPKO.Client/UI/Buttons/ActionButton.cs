using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.UI.Buttons;

public partial class ActionButton : Button
{
    private const string TooltipTextKey = "input.tooltip";

    [Export] public StringName InputAction { get; set; } = new StringName();

    [Export] public string NameTextKey { get; set; } = "";

    public void Setup(Localizer localizer, ActionKeyText actionKeyText)
    {
        localizer.Bind(this, PropertyName.TooltipText, TooltipTextKey, () => new Dictionary<string, object>
        {
            ["name"] = localizer.Text(NameTextKey),
            ["keys"] = actionKeyText.Format(InputAction),
        });
    }
}
