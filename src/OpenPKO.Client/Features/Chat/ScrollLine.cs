using Godot;

namespace OpenPKO.Client.Features.Chat;

public partial class ScrollLine : Panel
{
    private const float CharactersPerSecond = 18f;

    private readonly ScrollTextQueue _queue = new();

    private float _speed;

    [Export] public Control TextWindow { get; set; } = null!;

    [Export] public ChatTextLabel TextLabel { get; set; } = null!;

    public void Setup(EmoticonSet emoticons)
    {
        TextLabel.Setup(emoticons);
    }

    public override void _Ready()
    {
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        TextLabel.Position -= new Vector2(_speed * (float)delta, 0f);

        if (TextLabel.Position.X + TextLabel.Size.X > 0f)
        {
            return;
        }

        _queue.EndPass();
        StartPass();
    }

    public void Add(string text, int count)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        _queue.Add(text, count);

        if (!Visible)
        {
            StartPass();
        }
    }

    public void Clear()
    {
        _queue.Clear();
        StartPass();
    }

    private void StartPass()
    {
        var text = _queue.Current;

        Visible = text != null;
        SetProcess(Visible);

        if (text == null)
        {
            return;
        }

        var chatText = ChatText.Parse(text);

        TextLabel.SetChatText(chatText);
        TextLabel.Size = new Vector2(TextLabel.GetContentWidth(), TextWindow.Size.Y);
        TextLabel.Position = new Vector2(TextWindow.Size.X, 0f);

        _speed = CharactersPerSecond * TextLabel.Size.X / chatText.Length;
    }
}
