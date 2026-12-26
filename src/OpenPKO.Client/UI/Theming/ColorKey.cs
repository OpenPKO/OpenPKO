namespace OpenPKO.Client.UI.Theming;

public record ColorKey(string Name, string Description) : ThemeKey(Name, Description)
{
    public override ThemeGroup Group => ThemeGroup.Colors;
}
