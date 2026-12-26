using System.Collections.Generic;

namespace OpenPKO.Client.UI.Localization;

public record LocalizedText(string Key, IReadOnlyDictionary<string, object>? Arguments = null);
