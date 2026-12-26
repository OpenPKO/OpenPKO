using System;
using System.Linq;
using Godot;
using OpenPKO.Logging;

namespace OpenPKO.Client.UI;

public static class ProjectTheme
{
    public static void Apply(Theme? selected)
    {
        if (selected == null)
        {
            return;
        }

        if (ThemeDB.GetProjectTheme() is not { } projectTheme)
        {
            Log.Error("the project has no project theme to apply the selected theme to");

            return;
        }

        if (projectTheme == selected)
        {
            return;
        }

        projectTheme.MergeWith(selected);
        ClearStaleItems(projectTheme, selected);
        projectTheme.DefaultFont = selected.DefaultFont;
        projectTheme.DefaultFontSize = selected.DefaultFontSize;
        projectTheme.DefaultBaseScale = selected.DefaultBaseScale;
    }

    private static void ClearStaleItems(Theme applied, Theme selected)
    {
        foreach (var type in applied.GetTypeList())
        {
            foreach (var dataType in Enum.GetValues<Theme.DataType>().Where(dataType => dataType != Theme.DataType.Max))
            {
                foreach (var name in applied.GetThemeItemList(dataType, type))
                {
                    if (!selected.HasThemeItem(dataType, name, type))
                    {
                        applied.ClearThemeItem(dataType, name, type);
                    }
                }
            }

            if (applied.GetTypeVariationBase(type) != selected.GetTypeVariationBase(type))
            {
                applied.ClearTypeVariation(type);
            }
        }
    }
}
