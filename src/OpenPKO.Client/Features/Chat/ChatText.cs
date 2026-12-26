using System.Collections.Generic;
using System.Linq;
using OpenPKO.Contracts.Assets.Ui;

namespace OpenPKO.Client.Features.Chat;

public class ChatText
{
    private const int CodeLength = 3;

    private ChatText(IReadOnlyList<ChatTextPart> parts)
    {
        Parts = parts;
    }

    public IReadOnlyList<ChatTextPart> Parts { get; }

    public int Length => Parts.Sum(part => part.Length);

    public static ChatText Parse(string text)
    {
        var oneLine = text.ReplaceLineEndings(" ");
        var parts = new List<ChatTextPart>();
        var textStart = 0;

        for (var index = 0; index <= oneLine.Length - CodeLength; index++)
        {
            if (FindEmoticonIndex(oneLine, index) is not { } emoticonIndex)
            {
                continue;
            }

            if (index > textStart)
            {
                parts.Add(new ChatTextPart(oneLine[textStart..index]));
            }

            parts.Add(new ChatTextPart(oneLine.Substring(index, CodeLength), emoticonIndex));
            index += CodeLength - 1;
            textStart = index + 1;
        }

        if (textStart < oneLine.Length)
        {
            parts.Add(new ChatTextPart(oneLine[textStart..]));
        }

        return new ChatText(parts);
    }

    public ChatText Take(int length)
    {
        var taken = new List<ChatTextPart>();
        var left = length;

        foreach (var part in Parts.TakeWhile(_ => left > 0))
        {
            taken.Add(part.Length > left ? new ChatTextPart(part.Text[..left]) : part);
            left -= part.Length;
        }

        return new ChatText(taken);
    }

    private static int? FindEmoticonIndex(string text, int index)
    {
        if (text[index] != '#' || !char.IsAsciiDigit(text[index + 1]) || !char.IsAsciiDigit(text[index + 2]))
        {
            return null;
        }

        var emoticonIndex = ((text[index + 1] - '0') * 10) + (text[index + 2] - '0');

        return emoticonIndex < EmoticonFile.Count ? emoticonIndex : null;
    }
}
