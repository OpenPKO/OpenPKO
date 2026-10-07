using System.Collections.Generic;
using Top.Client.UI.Buttons;
using Top.Client.UI.Theming;

namespace Top.Client.Core;

public static class StyleCatalog
{
    public static readonly IReadOnlyList<StyleBuilder> Builders =
    [
        ButtonStyle.Build
    ];
}
