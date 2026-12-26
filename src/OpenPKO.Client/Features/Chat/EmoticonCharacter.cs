using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenPKO.Contracts.Assets.Ui;

namespace OpenPKO.Client.Features.Chat;

public static class EmoticonCharacter
{
    public const char First = '\uE000';

    public static char GetCharacter(int emoticonIndex)
    {
        return (char)(First + emoticonIndex);
    }

    public static string ReplaceCodes(string text)
    {
        return string.Concat(ChatText.Parse(text).Parts
            .Select(part => part.EmoticonIndex is { } index ? GetCharacter(index).ToString() : part.Text));
    }

    public static IReadOnlyList<EmoticonCode> FindCodes(string text)
    {
        var codes = new List<EmoticonCode>();
        var start = 0;

        foreach (var part in ChatText.Parse(text).Parts)
        {
            if (part.EmoticonIndex is { } index)
            {
                codes.Add(new EmoticonCode(start, start + part.Text.Length, index));
            }

            start += part.Text.Length;
        }

        return codes;
    }

    public static string RestoreCodes(string text)
    {
        var codes = new StringBuilder(text.Length);

        foreach (var character in text)
        {
            if (character - First is var index and >= 0 && index < EmoticonFile.Count)
            {
                codes.Append(new Emoticon(index, null).Code);
            }
            else
            {
                codes.Append(character);
            }
        }

        return codes.ToString();
    }
}
