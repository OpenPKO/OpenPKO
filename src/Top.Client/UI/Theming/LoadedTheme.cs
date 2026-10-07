using System.Collections.Generic;

namespace Top.Client.UI.Theming;

public record LoadedTheme(ResolvedTheme Theme, IReadOnlyDictionary<string, byte[]> Files);
