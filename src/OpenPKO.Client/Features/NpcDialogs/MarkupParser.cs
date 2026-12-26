using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace OpenPKO.Client.Features.NpcDialogs;

public static partial class MarkupParser
{
    private const char TagStart = '<';

    private const char TagEnd = '>';

    private const char NewLineLetter = 'n';

    private const char IndentLetter = 't';

    private const float MaximumCoordinate = 4096f;

    private static readonly Dictionary<char, MarkupPartKind> MarkedKinds = new()
    {
        ['b'] = MarkupPartKind.Npc,
        ['p'] = MarkupPartKind.Place,
        ['y'] = MarkupPartKind.Item,
        ['r'] = MarkupPartKind.Target,
        ['g'] = MarkupPartKind.Muted,
        ['j'] = MarkupPartKind.Place
    };

    public static IReadOnlyList<MarkupPart> Parse(string text)
    {
        var parts = new List<MarkupPart>();
        var pendingText = new StringBuilder();
        var kind = MarkupPartKind.Plain;
        var index = 0;

        while (index < text.Length)
        {
            if (text[index] == TagEnd)
            {
                AddTextWithLinks(parts, pendingText, kind);
                kind = MarkupPartKind.Plain;
                index++;
            }
            else if (text[index] != TagStart)
            {
                pendingText.Append(text[index]);
                index++;
            }
            else
            {
                var letter = index + 1 < text.Length ? text[index + 1] : default;

                if (letter is NewLineLetter or IndentLetter)
                {
                    AddTextWithLinks(parts, pendingText, kind);
                    AddPart(parts,
                        new MarkupPart(letter == NewLineLetter ? MarkupPartKind.NewLine : MarkupPartKind.Indent));
                    index += 2;
                }
                else if (MarkedKinds.TryGetValue(letter, out var markedKind))
                {
                    AddTextWithLinks(parts, pendingText, kind);
                    kind = markedKind;
                    index += 2;
                }
                else
                {
                    index++;
                }
            }
        }

        AddTextWithLinks(parts, pendingText, kind);

        return parts;
    }

    private static void AddTextWithLinks(List<MarkupPart> parts, StringBuilder pendingText, MarkupPartKind kind)
    {
        if (pendingText.Length == 0)
        {
            return;
        }

        var text = pendingText.ToString();
        var coordinates = Coordinates().Matches(text).Where(IsInRange).ToList();

        pendingText.Clear();

        if (kind != MarkupPartKind.Plain && coordinates.Count > 0
                                         && EndOf(coordinates[^1]) == text.TrimEnd().Length)
        {
            var last = coordinates[^1];
            var place = PlaceOf(last);

            AddPart(parts, new MarkupPart(MarkupPartKind.Link, text, PointOf(last),
                place.Length > 0 ? place : text[..last.Index].Trim()));

            return;
        }

        var start = 0;

        foreach (var coordinate in coordinates)
        {
            if (coordinate.Index > start)
            {
                AddPart(parts, new MarkupPart(kind, text[start..coordinate.Index]));
            }

            AddPart(parts, new MarkupPart(MarkupPartKind.Link, coordinate.Value, PointOf(coordinate),
                PlaceOf(coordinate)));
            start = EndOf(coordinate);
        }

        if (start < text.Length)
        {
            AddPart(parts, new MarkupPart(kind, text[start..]));
        }
    }

    private static void AddPart(List<MarkupPart> parts, MarkupPart part)
    {
        if (part.Kind == MarkupPartKind.Plain && parts.Count > 0 && parts[^1].Kind == MarkupPartKind.Plain)
        {
            parts[^1] = parts[^1] with { Text = parts[^1].Text + part.Text };

            return;
        }

        parts.Add(part);
    }

    private static bool IsInRange(Match coordinate)
    {
        var point = PointOf(coordinate);

        return point.X <= MaximumCoordinate && point.Y <= MaximumCoordinate;
    }

    private static Vector2 PointOf(Match coordinate)
    {
        return new Vector2(float.Parse(coordinate.Groups["x"].Value, CultureInfo.InvariantCulture),
            float.Parse(coordinate.Groups["y"].Value, CultureInfo.InvariantCulture));
    }

    private static string PlaceOf(Match coordinate)
    {
        return coordinate.Groups["place"].Value.Trim();
    }

    private static int EndOf(Match coordinate)
    {
        return coordinate.Index + coordinate.Length;
    }

    [GeneratedRegex(@"[(（]\s*(?:(?<place>[^()（）0-9,<>]+?)\s*)?(?<x>[0-9]+)\s*,\s*(?<y>[0-9]+)\s*[)）]")]
    private static partial Regex Coordinates();
}
