using System.Collections.Generic;

namespace Top.Client.UI.Localization;

public record LocalizedText(string Key, IReadOnlyDictionary<string, object>? Arguments = null);
