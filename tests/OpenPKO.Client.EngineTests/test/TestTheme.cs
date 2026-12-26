using System;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.EngineTests.Test;

public static class TestTheme
{
    private static readonly Lazy<LoadedTheme> LoadedNavyTheme = new Lazy<LoadedTheme>(LoadNavy);

    private static readonly Lazy<Theme> ComposedNavy =
        new Lazy<Theme>(() => ThemeLibrary.Compose(LoadedNavy, StyleCatalog.Builders));

    public static LoadedTheme LoadedNavy => LoadedNavyTheme.Value;

    public static Theme Navy => ComposedNavy.Value;

    private static LoadedTheme LoadNavy()
    {
        return Task.Run(() => ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId)).GetAwaiter().GetResult()!;
    }
}
