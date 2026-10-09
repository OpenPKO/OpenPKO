using System.Collections.Generic;
using System.Linq;
using Godot;

namespace Top.Client.EngineTests.Test.Features.Inventory;

public static class ThemeOverrides
{
    public static List<string> Below(Control root)
    {
        return Descendants(root)
            .Prepend(root)
            .SelectMany(control => control.GetPropertyList()
                .Select(property => property["name"].AsString())
                .Where(name => name.StartsWith("theme_override_") && control.Get(name).VariantType != Variant.Type.Nil)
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
