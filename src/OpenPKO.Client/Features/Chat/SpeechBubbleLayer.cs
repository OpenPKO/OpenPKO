using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Chat;

public partial class SpeechBubbleLayer : CanvasLayer
{
    private EmoticonSet _emoticons = null!;

    [Export] public PackedScene BubbleScene { get; set; } = null!;

    public void Setup(EmoticonSet emoticons)
    {
        _emoticons = emoticons;
    }

    public void Show(Nameplate speaker, string text)
    {
        var bubble = GetChildren().OfType<SpeechBubble>()
            .FirstOrDefault(shown => shown.Speaker == speaker && !shown.IsQueuedForDeletion());

        if (bubble == null)
        {
            bubble = BubbleScene.Instantiate<SpeechBubble>();

            AddChild(bubble);
            bubble.TextLabel.Setup(_emoticons);
        }

        MoveChild(bubble, -1);
        bubble.Show(speaker, ChatText.Parse(text));
    }
}
