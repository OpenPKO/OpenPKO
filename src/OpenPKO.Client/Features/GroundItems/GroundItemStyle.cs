using System.Collections.Generic;
using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.GroundItems;

public static class GroundItemStyle
{
    public static readonly StringName NameBox = "GroundItemNameBox";

    public static readonly StringName Name = "GroundItemName";

    public static readonly StringName GreyName = "GreyGroundItemName";

    public static readonly StringName GreenName = "GreenGroundItemName";

    public static readonly StringName PurpleName = "PurpleGroundItemName";

    public static readonly StringName RedOrangeName = "RedOrangeGroundItemName";

    public static readonly StringName GoldName = "GoldGroundItemName";

    public static readonly StringName QuestName = "QuestGroundItemName";

    public static readonly StringName Count = "GroundItemCount";

    public static readonly IReadOnlyDictionary<ColorKey, StringName> RarityNames = new Dictionary<ColorKey, StringName>
    {
        [ThemeRegistry.RarityWhite] = Name,
        [ThemeRegistry.RarityGrey] = GreyName,
        [ThemeRegistry.RarityGreen] = GreenName,
        [ThemeRegistry.RarityPurple] = PurpleName,
        [ThemeRegistry.RarityRedOrange] = RedOrangeName,
        [ThemeRegistry.RarityGold] = GoldName
    };

    private const int FontSize = 12;

    private const int NameBoxRadius = 2;

    private const int NameBoxHorizontalMargin = 5;

    private static readonly StringName PanelContainerType = "PanelContainer";

    public static void Build(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(NameBox, PanelContainerType);
        theme.SetStylebox("panel", NameBox, StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.WorldBarBackground),
            NameBoxRadius, NameBoxHorizontalMargin));

        LabelStyleFactory.Add(theme, Name, context.Get(ThemeRegistry.RarityWhite),
            context.Get(ThemeRegistry.Body, FontWeight.Medium), FontSize);

        foreach (var (key, variation) in RarityNames)
        {
            if (key != ThemeRegistry.RarityWhite)
            {
                LabelStyleFactory.AddVariant(theme, variation, Name, context.Get(key));
            }
        }

        LabelStyleFactory.AddVariant(theme, QuestName, Name, context.Get(ThemeRegistry.QuestItem));
        LabelStyleFactory.Add(theme, Count, context.Get(ThemeRegistry.HudText),
            context.Get(ThemeRegistry.Body, FontWeight.SemiBold), FontSize);
    }
}
