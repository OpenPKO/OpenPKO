using System.Collections.Generic;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public record ChangelogVersion(string Name, string ReleaseDate, IReadOnlyList<ChangelogSection> Sections);
