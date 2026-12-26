using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Features.Inventory;

public static class ItemRarityColors
{
    public static ColorKey KeyOf(int? rarity)
    {
        return rarity switch
        {
            0 => ThemeRegistry.RarityGrey,
            3 or 4 => ThemeRegistry.RarityGreen,
            5 or 6 => ThemeRegistry.RarityPurple,
            7 or 8 => ThemeRegistry.RarityRedOrange,
            9 => ThemeRegistry.RarityGold,
            _ => ThemeRegistry.RarityWhite,
        };
    }
}
