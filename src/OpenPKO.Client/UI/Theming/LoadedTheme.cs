using System.Collections.Generic;

namespace OpenPKO.Client.UI.Theming;

public record LoadedTheme(ResolvedTheme Theme, IReadOnlyDictionary<string, byte[]> Files);
