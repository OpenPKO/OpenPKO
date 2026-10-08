namespace Top.Client.UI.Theming;

public record ColorKey(string Name, string Description, ColorKey? Fallback = null) : ThemeKey(Name, Description)
{
    public override ThemeGroup Group => ThemeGroup.Colors;
}
