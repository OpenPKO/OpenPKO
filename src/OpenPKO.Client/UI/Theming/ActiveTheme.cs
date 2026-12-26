using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpenPKO.Logging;

namespace OpenPKO.Client.UI.Theming;

public class ActiveTheme(ThemeLibrary library, IReadOnlyList<StyleBuilder> builders)
{
    public event Action? Changed;

    public string? Id { get; private set; }

    public ThemeContext? Context { get; private set; }

    public string? Start(string selectedId)
    {
        if (LoadNow(selectedId) is { } selected)
        {
            Apply(selected);

            return null;
        }

        if (LoadNow(ThemeLibrary.NavyId) is not { } navy)
        {
            Log.Error($"the theme {selectedId} and the fallback theme {ThemeLibrary.NavyId} did not load");

            return $"The selected theme ({selectedId}) and {ThemeLibrary.NavyId} did not load.";
        }

        Log.Warning($"the theme {selectedId} did not load, the game uses {navy.Theme.Name}");

        Apply(navy);

        return $"The selected theme ({selectedId}) did not load. The game uses {navy.Theme.Name}.";
    }

    public Task<IReadOnlyList<ResolvedTheme>> ListSelectable()
    {
        return library.LoadAll();
    }

    public async Task<bool> Select(string id)
    {
        if (await library.Load(id) is not { } loaded)
        {
            return false;
        }

        Apply(loaded);

        return true;
    }

    private LoadedTheme? LoadNow(string id)
    {
        return Task.Run(() => library.Load(id)).GetAwaiter().GetResult();
    }

    private void Apply(LoadedTheme loaded)
    {
        var context = ThemeContext.FromBytes(loaded.Theme, loaded.Files);

        ProjectTheme.Apply(ThemeLibrary.Compose(context, builders));

        Context = context;
        Id = loaded.Theme.Id;

        Changed?.Invoke();
    }
}
