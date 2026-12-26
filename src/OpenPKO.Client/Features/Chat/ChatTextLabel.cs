using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Chat;

public partial class ChatTextLabel : RichTextLabel
{
    public const int PictureSize = 18;

    private EmoticonSet _emoticons = null!;

    public void Setup(EmoticonSet emoticons)
    {
        _emoticons = emoticons;
    }

    public void SetChatText(ChatText text)
    {
        Clear();
        AddChatText(text);
    }

    public void AddChatText(ChatText text)
    {
        foreach (var part in text.Parts)
        {
            if (part.EmoticonIndex is { } index && _emoticons.Emoticons.ElementAtOrDefault(index)?.Picture is { } picture)
            {
                AddImage(picture, PictureSize, PictureSize);
            }
            else
            {
                AddText(part.Text);
            }
        }
    }
}
