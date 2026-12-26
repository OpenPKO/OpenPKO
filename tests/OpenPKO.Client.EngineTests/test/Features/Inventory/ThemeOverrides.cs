using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenPKO.Client.EngineTests.Test.Features.Inventory;

public static class ThemeOverrides
{
    private static readonly string[] SpacingNames =
    [
        "theme_override_constants/separation",
        "theme_override_constants/h_separation",
        "theme_override_constants/v_separation",
        "theme_override_constants/margin_left",
        "theme_override_constants/margin_top",
        "theme_override_constants/margin_right",
        "theme_override_constants/margin_bottom"
    ];

    public static List<string> BelowExceptSpacing(Control root)
    {
        return Descendants(root)
            .Prepend(root)
            .SelectMany(control => control.GetPropertyList()
                .Select(property => property["name"].AsString())
                .Where(name => name.StartsWith("theme_override_") && !SpacingNames.Contains(name)
                    && control.Get(name).VariantType != Variant.Type.Nil)
                .Select(name => $"{root.GetPathTo(control)}: {name}"))
            .ToList();
    }

    public static IEnumerable<Control> Descendants(Node root)
    {
        foreach (var child in root.GetChildren())
        {
            if (child is Control control)
            {
                yield return control;
            }

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
