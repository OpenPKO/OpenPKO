using System.Collections.Generic;
using Top.Client.Features.MainMenu.Lists;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Fields;
using Top.Client.UI.Popups;
using Top.Client.UI.Theming;

namespace Top.Client.Core;

public static class StyleCatalog
{
    public static readonly IReadOnlyList<StyleBuilder> Builders =
    [
        BaseControlStyle.Build,
        IconStyle.Build,
        ButtonStyle.Build,
        IconCaptionButtonStyle.Build,
        IconButtonStyle.Build,
        SceneMenuItemStyle.Build,
        SceneActionStyle.Build,
        SceneFieldStyle.Build,
        CodeFieldStyle.Build,
        DropdownStyle.Build,
        ListActionRowStyle.Build,
        RowIconButtonStyle.Build,
        ListRowStyle.Build,
        InlineConfirmationStyle.Build,
        FadingListStyle.Build,
        SceneSearchFieldStyle.Build,
        WindowStyle.Build,
        PopupStyle.Build
    ];
}
