namespace OpenPKO.Client.UI.Theming;

public record ShapeKey(string Name, string Description) : ThemeKey(Name, Description)
{
    public override ThemeGroup Group => ThemeGroup.Shapes;
}
