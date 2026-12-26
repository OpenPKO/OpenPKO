using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Craft;

public static class CraftingGameStyle
{
    public static readonly StringName Die = "CraftingGameDie";

    public static readonly StringName IdleDie = "IdleCraftingGameDie";

    public static readonly StringName Sum = "CraftingGameSum";

    public static readonly StringName FaceStyleName = "face";

    public static readonly StringName PipColorName = "pip_color";

    private const int SumFontSize = 13;

    private static readonly StringName ControlType = "Control";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Die, ControlType);
        theme.SetStylebox(FaceStyleName, Die, StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.SurfaceField),
            context.Get(ThemeRegistry.BorderNormal), context.Get(ThemeRegistry.BorderWidth),
            context.Get(ThemeRegistry.ControlRadius)));
        theme.SetColor(PipColorName, Die, context.Get(ThemeRegistry.TextPrimary));

        theme.SetTypeVariation(IdleDie, Die);
        theme.SetStylebox(FaceStyleName, IdleDie, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.SurfaceField), context.Get(ThemeRegistry.BorderFaint),
            context.Get(ThemeRegistry.BorderWidth), context.Get(ThemeRegistry.ControlRadius)));
        theme.SetColor(PipColorName, IdleDie, context.Get(ThemeRegistry.TextDisabled));

        LabelStyleFactory.Add(theme, Sum, context.Get(ThemeRegistry.TextSecondary),
            context.Get(ThemeRegistry.Mono, FontWeight.SemiBold), SumFontSize);
    }
}
