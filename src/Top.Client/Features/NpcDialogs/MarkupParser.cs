using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Top.Client.Features.NpcDialogs;

public static partial class MarkupParser
{
    private const char TagStart = '<';

    private const char TagEnd = '>';

    private const char NewLineLetter = 'n';

    private const char IndentLetter = 't';

    private const char LinkLetter = 'j';

    private static readonly Dictionary<char, MarkupPartKind> MarkedKinds = new()
    {
        ['b'] = MarkupPartKind.Npc,
        ['p'] = MarkupPartKind.Place,
        ['y'] = MarkupPartKind.Item,
        ['r'] = MarkupPartKind.Target,
        ['g'] = MarkupPartKind.Muted,
        [LinkLetter] = MarkupPartKind.Place
    };

    public static IReadOnlyList<MarkupPart> Parse(string text)
    {
        var parts = new List<MarkupPart>();
        var plain = new StringBuilder();
        var index = 0;

        while (index < text.Length)
        {
            if (text[index] == TagEnd)
            {
                index++;
            }
            else if (text[index] != TagStart)
            {
                plain.Append(text[index]);
                index++;
            }
            else
            {
                index = ReadTag(text, index, parts, plain);
            }
        }

        AddPlain(parts, plain);

        return parts;
    }

    private static int ReadTag(string text, int start, List<MarkupPart> parts, StringBuilder plain)
    {
        var letter = start + 1 < text.Length ? text[start + 1] : TagStart;

        if (letter is NewLineLetter or IndentLetter && start + 2 < text.Length && text[start + 2] == TagEnd)
        {
            AddPart(parts, plain, new MarkupPart(letter == NewLineLetter ? MarkupPartKind.NewLine : MarkupPartKind.Indent));

            return start + 3;
        }

        if (!MarkedKinds.TryGetValue(letter, out var kind))
        {
            var end = FindContentEnd(text, start + 1);
            var literalEnd = IsTagEnd(text, end) ? end + 1 : end;

            plain.Append(text, start, literalEnd - start);

            return literalEnd;
        }

        var contentEnd = FindContentEnd(text, start + 2);
        var content = text[(start + 2)..contentEnd];

        if (!IsTagEnd(text, contentEnd))
        {
            plain.Append(content);

            return contentEnd;
        }

        if (content.Length > 0)
        {
            AddPart(parts, plain, letter == LinkLetter ? ParseLink(content) : new MarkupPart(kind, content));
        }

        return contentEnd + 1;
    }

    private static MarkupPart ParseLink(string content)
    {
        var match = Coordinates().Match(content);

        if (!match.Success)
        {
            return new MarkupPart(MarkupPartKind.Place, content);
        }

        var point = new Vector2(float.Parse(match.Groups["x"].Value, CultureInfo.InvariantCulture),
            float.Parse(match.Groups["y"].Value, CultureInfo.InvariantCulture));

        return new MarkupPart(MarkupPartKind.Link, content, point);
    }

    private static int FindContentEnd(string text, int start)
    {
        var end = text.IndexOfAny([TagStart, TagEnd], start);

        return end < 0 ? text.Length : end;
    }

    private static bool IsTagEnd(string text, int index)
    {
        return index < text.Length && text[index] == TagEnd;
    }

    private static void AddPart(List<MarkupPart> parts, StringBuilder plain, MarkupPart part)
    {
        AddPlain(parts, plain);
        parts.Add(part);
    }

    private static void AddPlain(List<MarkupPart> parts, StringBuilder plain)
    {
        if (plain.Length == 0)
        {
            return;
        }

        parts.Add(new MarkupPart(MarkupPartKind.Plain, plain.ToString()));
        plain.Clear();
    }

    [GeneratedRegex(@"\(\s*(?<x>\d+)\s*,\s*(?<y>\d+)\s*\)\s*$")]
    private static partial Regex Coordinates();
}
