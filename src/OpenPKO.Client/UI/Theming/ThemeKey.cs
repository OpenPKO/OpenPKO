namespace OpenPKO.Client.UI.Theming;

public abstract record ThemeKey(string Name, string Description)
{
    public abstract ThemeGroup Group { get; }
}
