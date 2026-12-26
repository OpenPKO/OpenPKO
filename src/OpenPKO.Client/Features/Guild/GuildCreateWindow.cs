using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Messages;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Guild;

public partial class GuildCreateWindow : PopupBase
{
    private const string TitleKey = "guild.create.title";

    private const int LongestNameBytes = 16;

    private const int LongestPasswordBytes = 16;

    private const char FullWidthSpace = (char)0x3000;

    private Localizer _localizer = null!;

    private bool _isAnswerPending;

    [Signal]
    public delegate void CreateRequestedEventHandler(string guildName, string password);

    [Signal]
    public delegate void CancelledEventHandler();

    [Export] public LineEdit NameEdit { get; set; } = null!;

    [Export] public LineEdit PasswordEdit { get; set; } = null!;

    [Export] public LineEdit RepeatedPasswordEdit { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button CreateButton { get; set; } = null!;

    [Export] public MessagePopup FaultPopup { get; set; } = null!;

    protected override Control? FirstFocus => NameEdit;

    public override void _Ready()
    {
        base._Ready();

        NameEdit.MaxLength = LongestNameBytes;
        PasswordEdit.MaxLength = LongestPasswordBytes;
        RepeatedPasswordEdit.MaxLength = LongestPasswordBytes;

        foreach (var edit in new[] { NameEdit, PasswordEdit, RepeatedPasswordEdit })
        {
            edit.TextChanged += _ => EnableCreateButton();
            edit.TextSubmitted += _ => Create();
            edit.GuiInput += received => CloseOnCancel(edit, received);
        }

        CancelButton.Pressed += Close;
        CreateButton.Pressed += Create;
        VisibilityChanged += CancelOnHide;
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void Open()
    {
        NameEdit.Text = string.Empty;
        PasswordEdit.Text = string.Empty;
        RepeatedPasswordEdit.Text = string.Empty;
        _isAnswerPending = true;

        EnableCreateButton();
        OpenCentered();
    }

    protected override void Accept()
    {
        Create();
    }

    private void Create()
    {
        if (IsClosing || FaultPopup.Visible)
        {
            return;
        }

        if (FindFaultKey() is { } faultKey)
        {
            FaultPopup.Open(_localizer.Text(TitleKey), _localizer.Text(faultKey));

            return;
        }

        _isAnswerPending = false;

        Close();

        EmitSignal(SignalName.CreateRequested, NameEdit.Text, PasswordEdit.Text);
    }

    private string? FindFaultKey()
    {
        var guildName = NameEdit.Text;
        var password = PasswordEdit.Text;

        if (guildName.Length == 0)
        {
            return "guild.fault.name-empty";
        }

        if (!guildName.All(IsNameCharacter))
        {
            return "guild.fault.name-character";
        }

        if (ServerText.CountBytes(guildName) > LongestNameBytes)
        {
            return "guild.fault.name-too-long";
        }

        if (password.Length == 0)
        {
            return "guild.fault.password-empty";
        }

        if (password.Contains('\''))
        {
            return "guild.fault.password-apostrophe";
        }

        if (password != RepeatedPasswordEdit.Text)
        {
            return "guild.fault.passwords-different";
        }

        return ServerText.CountBytes(password) > LongestPasswordBytes ? "guild.fault.password-too-long" : null;
    }

    private static bool IsNameCharacter(char character)
    {
        return char.IsAsciiLetterOrDigit(character) || character == ' '
            || (!char.IsAscii(character) && character != FullWidthSpace);
    }

    private void CloseOnCancel(LineEdit edit, InputEvent received)
    {
        if (received.IsActionPressed(InputActionName.Cancel))
        {
            edit.AcceptEvent();
            Close();
        }
    }

    private void EnableCreateButton()
    {
        CreateButton.Disabled =
            NameEdit.Text.Length == 0 || PasswordEdit.Text.Length == 0 || RepeatedPasswordEdit.Text.Length == 0;
    }

    private void CancelOnHide()
    {
        if (Visible || !_isAnswerPending)
        {
            return;
        }

        _isAnswerPending = false;

        EmitSignal(SignalName.Cancelled);
    }
}
