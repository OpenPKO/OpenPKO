using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace OpenPKO.Client.Features.MainMenu.Changelog;

public static partial class ChangelogReader
{
    private const string ResourceName = "CHANGELOG.md";

    private const string SectionStart = "### ";

    private const string EntryStart = "- ";

    public static IReadOnlyList<ChangelogVersion> ReadEmbedded()
    {
        using var stream = typeof(ChangelogReader).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException($"the client build does not contain {ResourceName}");
        using var reader = new StreamReader(stream);

        return Parse(reader.ReadToEnd());
    }

    public static IReadOnlyList<ChangelogVersion> Parse(string text)
    {
        var headings = VersionHeadingPattern().Matches(text);

        return headings.Select((heading, index) =>
        {
            var start = heading.Index + heading.Length;
            var end = index + 1 < headings.Count ? headings[index + 1].Index : text.Length;

            return new ChangelogVersion(heading.Groups["name"].Value, heading.Groups["date"].Value,
                ParseSections(text[start..end]));
        }).ToList();
    }

    private static List<ChangelogSection> ParseSections(string text)
    {
        var sections = new List<ChangelogSection>();
        var entries = new List<string>();

        foreach (var line in text.Split('\n'))
        {
            if (line.StartsWith(SectionStart, StringComparison.Ordinal))
            {
                entries = [];
                sections.Add(new ChangelogSection(line[SectionStart.Length..].Trim(), entries));
            }
            else if (line.StartsWith(EntryStart, StringComparison.Ordinal))
            {
                entries.Add(line[EntryStart.Length..].Trim());
            }
            else if (entries.Count > 0 && !string.IsNullOrWhiteSpace(line))
            {
                entries[^1] += " " + line.Trim();
            }
        }

        return sections;
    }

    [GeneratedRegex(@"^## (?<name>\S+) \((?<date>[^)]+)\)\r?$", RegexOptions.Multiline)]
    private static partial Regex VersionHeadingPattern();
}
