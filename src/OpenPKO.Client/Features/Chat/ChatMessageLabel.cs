using Godot;

namespace OpenPKO.Client.Features.Chat;

public partial class ChatMessageLabel : ChatTextLabel
{
    private readonly ChatMessageHeader _header;

    private string? _hoveredName;

    public ChatMessageLabel(ChatMessage message, ChatMessageHeader header, bool isHighlighted, double shownAt,
        EmoticonSet emoticons)
    {
        Message = message;
        ShownAt = shownAt;
        Setup(emoticons);

        _header = header;
        ThemeTypeVariation = ChatPanelStyle.FindMessageVariation(message.Channel, isHighlighted);
        FitContent = true;
        ScrollActive = false;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MetaUnderlined = false;
        MouseFilter = MouseFilterEnum.Pass;
    }

    [Signal] public delegate void NameMenuRequestedEventHandler(string playerName, Vector2 position);

    public ChatMessage Message { get; }

    public double ShownAt { get; }

    public override void _Ready()
    {
        MetaHoverStarted += meta => _hoveredName = meta.AsString();
        MetaHoverEnded += _ => _hoveredName = null;
        GuiInput += AcceptNamePress;
        GuiInput += RequestNameMenu;

        PushBold();

        if (_header.ChannelTag != null)
        {
            AddText($"{_header.ChannelTag} ");
        }

        if (_header.AddressWord != null)
        {
            AddText($"{_header.AddressWord} ");
        }

        if (_header.Name != null)
        {
            AddName(_header.Name);
            AddText(": ");
        }

        Pop();
        AddChatText(ChatText.Parse(Message.Text));
    }

    private void AcceptNamePress(InputEvent received)
    {
        if (_hoveredName != null && received is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true })
        {
            AcceptEvent();
        }
    }

    private void RequestNameMenu(InputEvent received)
    {
        if (_hoveredName is not { } playerName
            || received is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } click)
        {
            return;
        }

        AcceptEvent();
        EmitSignal(SignalName.NameMenuRequested, playerName, click.GlobalPosition);
    }

    private void AddName(string name)
    {
        if (_header.ReplyName != name)
        {
            AddText(name);

            return;
        }

        PushMeta(name);
        AddText(name);
        Pop();
    }
}
