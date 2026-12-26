using System.Collections.Generic;
using System.Linq;

namespace OpenPKO.Client.UI.Theming;

public record ThemeFontSource(string? VariableFile, IReadOnlyDictionary<FontWeight, string> Files)
{
    public IEnumerable<string> Paths => VariableFile != null ? [VariableFile] : Files.Values.Distinct();
}
