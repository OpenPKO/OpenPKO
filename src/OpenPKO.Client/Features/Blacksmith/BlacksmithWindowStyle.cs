using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Blacksmith;

public static class BlacksmithWindowStyle
{
    public static readonly StringName Plus = "BlacksmithWindowPlus";

    public static readonly StringName MainItemName = "BlacksmithWindowMainItemName";

    public static readonly StringName GemMainItemName = "GemBlacksmithWindowMainItemName";

    public static readonly StringName RowLabel = "BlacksmithWindowRowLabel";

    public static readonly StringName RowValue = "BlacksmithWindowRowValue";

    public static readonly StringName TertiaryRowValue = "TertiaryBlacksmithWindowRowValue";

    public static readonly StringName ChangedRowValue = "ChangedBlacksmithWindowRowValue";

    public static readonly StringName ChangeArrow = "BlacksmithWindowChangeArrow";

    public static readonly StringName SocketDot = "BlacksmithWindowSocketDot";

    public static readonly StringName ActionBlockText = "BlacksmithWindowActionBlockText";

    public static readonly StringName HintText = "BlacksmithWindowHintText";

    public static readonly StringName ProgressSection = "BlacksmithWindowProgressSection";

    public static readonly StringName ProgressTitle = "BlacksmithWindowProgressTitle";

    public static readonly StringName ProgressTime = "BlacksmithWindowProgressTime";

    public static readonly StringName ProgressLine = "BlacksmithWindowProgressLine";

    public static readonly StringName SocketRingColorName = "ring_color";

    public static readonly IReadOnlyDictionary<ColorKey, StringName> RarityMainItemNames =
        new Dictionary<ColorKey, StringName>
        {
            [ThemeRegistry.RarityWhite] = MainItemName,
            [ThemeRegistry.RarityGrey] = "GreyBlacksmithWindowMainItemName",
            [ThemeRegistry.RarityGreen] = "GreenBlacksmithWindowMainItemName",
            [ThemeRegistry.RarityPurple] = "PurpleBlacksmithWindowMainItemName",
            [ThemeRegistry.RarityRedOrange] = "RedOrangeBlacksmithWindowMainItemName",
            [ThemeRegistry.RarityGold] = "GoldBlacksmithWindowMainItemName",
        };

    private const int PlusFontSize = 16;

    private const int MainItemNameFontSize = 16;

    private const int RowFontSize = 13;

    private const int ChangeArrowFontSize = 14;

    private const int ProgressTimeFontSize = 12;

    private const int ProgressSectionTopMargin = Spacing.Space12;

    private static readonly StringName ControlType = "Control";

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName ProgressBarType = "ProgressBar";

    public static void Build(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, Plus, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), PlusFontSize);

        BuildMainItemNames(theme, context);

        LabelStyleFactory.Add(theme, RowLabel, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), RowFontSize);
        LabelStyleFactory.Add(theme, RowValue, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), RowFontSize);
        LabelStyleFactory.AddVariant(theme, TertiaryRowValue, RowValue, context.Get(ThemeRegistry.TextTertiary));
        LabelStyleFactory.AddVariant(theme, ChangedRowValue, RowValue, context.Get(ThemeRegistry.AccentText),
            context.Get(ThemeRegistry.Body, FontWeight.Bold));
        LabelStyleFactory.AddVariant(theme, ChangeArrow, IconStyle.Icon, context.Get(ThemeRegistry.TextTertiary),
            fontSize: ChangeArrowFontSize);

        theme.SetTypeVariation(SocketDot, ControlType);
        theme.SetColor(SocketRingColorName, SocketDot, context.Get(ThemeRegistry.BlacksmithWindowSocketRing));

        LabelStyleFactory.Add(theme, ActionBlockText, context.Get(ThemeRegistry.StatusWarning),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), RowFontSize);
        LabelStyleFactory.Add(theme, HintText, context.Get(ThemeRegistry.TextTertiary),
            context.Get(ThemeRegistry.Body, FontWeight.Regular), RowFontSize);

        BuildProgress(theme, context);
    }

    private static void BuildMainItemNames(Theme theme, ThemeContext context)
    {
        LabelStyleFactory.Add(theme, MainItemName, context.Get(ThemeRegistry.RarityWhite),
            context.Get(ThemeRegistry.Body, FontWeight.Bold), MainItemNameFontSize);

        foreach (var (key, variation) in RarityMainItemNames)
        {
            if (key != ThemeRegistry.RarityWhite)
            {
                LabelStyleFactory.AddVariant(theme, variation, MainItemName, context.Get(key));
            }
        }

        LabelStyleFactory.AddVariant(theme, GemMainItemName, MainItemName, Colors.White);
    }

    private static void BuildProgress(Theme theme, ThemeContext context)
    {
        var section = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner);

        section.DrawCenter = false;
        section.BorderColor = context.Get(ThemeRegistry.WindowDivider);
        section.BorderWidthTop = context.Get(ThemeRegistry.BorderWidth);
        section.ContentMarginTop = ProgressSectionTopMargin;

        theme.SetTypeVariation(ProgressSection, PanelContainerType);
        theme.SetStylebox("panel", ProgressSection, section);

        LabelStyleFactory.Add(theme, ProgressTitle, context.Get(ThemeRegistry.TextPrimary),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), RowFontSize);
        LabelStyleFactory.Add(theme, ProgressTime, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), ProgressTimeFontSize);

        theme.SetTypeVariation(ProgressLine, ProgressBarType);
        theme.SetStylebox("background", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarTrack), StyleBoxFactory.SquareCorner));
        theme.SetStylebox("fill", ProgressLine,
            StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.LoadingBarFill), StyleBoxFactory.SquareCorner));
    }
}
