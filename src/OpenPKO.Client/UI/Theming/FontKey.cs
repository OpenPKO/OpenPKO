using System.Collections.Generic;

namespace OpenPKO.Client.UI.Theming;

public record FontKey(string Name, string Description, IReadOnlyList<FontWeight> Weights) : ThemeKey(Name, Description)
{
    public override ThemeGroup Group => ThemeGroup.Fonts;
}
