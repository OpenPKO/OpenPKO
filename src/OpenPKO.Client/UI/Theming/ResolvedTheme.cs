using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.UI.Theming;

public record ResolvedTheme(string Id, string Name, IReadOnlyDictionary<ThemeKey, object> Values)
{
    public Color Get(ColorKey key)
    {
        return (Color)Values[key];
    }

    public ThemeFontSource Get(FontKey key)
    {
        return (ThemeFontSource)Values[key];
    }

    public int Get(ShapeKey key)
    {
        return (int)Values[key];
    }

    public ThemeShadow Get(ShadowKey key)
    {
        return (ThemeShadow)Values[key];
    }

    public ThemeCursor Get(CursorStateKey key)
    {
        return (ThemeCursor)Values[key];
    }
}
