using System.Collections.Generic;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Popups;
using Top.Client.UI.Theming;

namespace Top.Client.Core;

public static class StyleCatalog
{
    public static readonly IReadOnlyList<StyleBuilder> Builders =
    [
        BaseControlStyle.Build,
        ButtonStyle.Build,
        WindowStyle.Build,
        PopupStyle.Build
    ];
}
