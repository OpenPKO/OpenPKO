namespace OpenPKO.Client.UI.Theming;

public record CursorStateKey(string Name, string Description, CursorStateKey? Fallback = null)
    : ThemeKey(Name, Description)
{
    public override ThemeGroup Group => ThemeGroup.Cursors;
}
