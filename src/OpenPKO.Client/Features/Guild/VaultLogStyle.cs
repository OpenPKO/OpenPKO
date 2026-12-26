using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Guild;

public static class VaultLogStyle
{
    public static readonly StringName Time = "VaultLogTime";

    public static readonly StringName Member = "VaultLogMember";

    public static readonly StringName FormerMember = "FormerVaultLogMember";

    public static readonly StringName Action = "VaultLogAction";

    public static readonly StringName WarningAction = "WarningVaultLogAction";

    public static readonly StringName Item = "VaultLogItem";

    public static readonly StringName Gold = "VaultLogGold";

    private const int TextFontSize = 13;

    private const int NumberFontSize = 12;

    public static void Build(Theme theme, ThemeContext context)
    {
        var primary = context.Get(ThemeRegistry.TextPrimary);
        var tertiary = context.Get(ThemeRegistry.TextTertiary);
        var strong = context.Get(ThemeRegistry.Body, FontWeight.SemiBold);

        LabelStyleFactory.Add(theme, Time, tertiary, context.Get(ThemeRegistry.Mono, FontWeight.Medium),
            NumberFontSize);
        LabelStyleFactory.Add(theme, Member, primary, strong, TextFontSize);
        LabelStyleFactory.AddVariant(theme, FormerMember, Member, tertiary);
        LabelStyleFactory.Add(theme, Action, context.Get(ThemeRegistry.StatusSuccess), strong, TextFontSize);
        LabelStyleFactory.AddVariant(theme, WarningAction, Action, context.Get(ThemeRegistry.StatusWarning));
        LabelStyleFactory.Add(theme, Item, primary, context.Get(ThemeRegistry.Body, FontWeight.Medium), TextFontSize);
        LabelStyleFactory.Add(theme, Gold, primary, context.Get(ThemeRegistry.Mono, FontWeight.SemiBold),
            NumberFontSize);
    }
}
