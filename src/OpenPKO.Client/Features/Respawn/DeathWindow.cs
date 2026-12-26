using Godot;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;

namespace OpenPKO.Client.Features.Respawn;

public partial class DeathWindow : Control
{
    private const string LandTitleKey = "death-window.title";

    private const string ShipTitleKey = "death-window.ship-title";

    private const string LandTextKey = "death-window.land";

    private const string ShipTextKey = "death-window.ship";

    private const string ShipNoticeKey = "death-window.ship-notice";

    private const string LandButtonKey = "death-window.revive-in-town";

    private const string ShipButtonKey = "death-window.return-to-spawn";

    private const string OfferTitleKey = "revive-offer.title";

    private const string OfferAcceptKey = "revive-offer.accept";

    private const float RiseAboveCenter = 80f;

    private Localizer _localizer = null!;

    private ReviveOffer? _shownOffer;

    [Signal] public delegate void TownRespawnRequestedEventHandler();

    [Signal] public delegate void ReviveOfferAnsweredEventHandler(bool isAccepted);

    [Export] public WindowFrame Frame { get; set; } = null!;

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public Control Notice { get; set; } = null!;

    [Export] public Label NoticeLabel { get; set; } = null!;

    [Export] public Button TownButton { get; set; } = null!;

    [Export] public ConfirmPopup ReviveOfferPopup { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        localizer.Bind(NoticeLabel, Label.PropertyName.Text, ShipNoticeKey);
    }

    public override void _Ready()
    {
        TownButton.Pressed += () => EmitSignal(SignalName.TownRespawnRequested);
        ReviveOfferPopup.Confirmed += () => AnswerOffer(true);
        ReviveOfferPopup.Closed += () => AnswerOffer(false);
    }

    public void ShowPrompt(DeathPrompt prompt)
    {
        ShowWindow(prompt);
        ShowOffer(prompt.Offer);
    }

    private void ShowWindow(DeathPrompt prompt)
    {
        if (prompt.IsWindowOpen && !Frame.Visible)
        {
            MoveToOpeningPosition();
        }

        Frame.Visible = prompt.IsWindowOpen;

        if (!prompt.IsWindowOpen)
        {
            return;
        }

        _localizer.Bind(Frame.TitleLabel, Label.PropertyName.Text, prompt.IsOnShip ? ShipTitleKey : LandTitleKey);
        _localizer.Bind(MessageLabel, Label.PropertyName.Text, prompt.IsOnShip ? ShipTextKey : LandTextKey);
        _localizer.Bind(TownButton, Button.PropertyName.Text, prompt.IsOnShip ? ShipButtonKey : LandButtonKey);

        Notice.Visible = prompt.IsOnShip;
        TownButton.Disabled = prompt.IsTownRespawnSent;
    }

    private void MoveToOpeningPosition()
    {
        Frame.OffsetLeft = 0f;
        Frame.OffsetRight = 0f;
        Frame.OffsetTop = -RiseAboveCenter;
        Frame.OffsetBottom = -RiseAboveCenter;
    }

    private void ShowOffer(ReviveOffer? offer)
    {
        if (offer == _shownOffer)
        {
            return;
        }

        _shownOffer = offer;

        if (offer == null)
        {
            ReviveOfferPopup.Hide();

            return;
        }

        ReviveOfferPopup.Open(_localizer.Text(OfferTitleKey), offer.Text, _localizer.Text(OfferAcceptKey), false);
    }

    private void AnswerOffer(bool isAccepted)
    {
        _shownOffer = null;

        EmitSignal(SignalName.ReviveOfferAnswered, isAccepted);
    }
}
