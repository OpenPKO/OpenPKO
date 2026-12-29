using System.Collections.Generic;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public record ChangelogSection(string Title, IReadOnlyList<string> Entries);
