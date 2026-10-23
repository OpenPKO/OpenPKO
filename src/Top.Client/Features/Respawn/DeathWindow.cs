using Godot;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Client.UI.Popups;

namespace Top.Client.Features.Respawn;

public partial class DeathWindow : Control
{
    private const string LandTitleKey = "death-window.title";

    private const string BoatTitleKey = "death-window.boat-title";

    private const string LandTextKey = "death-window.land";

    private const string BoatTextKey = "death-window.boat";

    private const string BoatNoticeKey = "death-window.boat-notice";

    private const string LandButtonKey = "death-window.revive-in-town";

    private const string BoatButtonKey = "death-window.return-to-spawn";

    private const string OfferTitleKey = "revive-offer.title";

    private const string OfferAcceptKey = "revive-offer.accept";

    private Localizer _localizer = null!;

    private ReviveOffer? _shownOffer;

    [Signal] public delegate void TownRespawnRequestedEventHandler();

    [Signal] public delegate void ReviveOfferAnsweredEventHandler(bool isAccepted);

    [Export] public Control Center { get; set; } = null!;

    [Export] public WindowFrame Frame { get; set; } = null!;

    [Export] public Label MessageLabel { get; set; } = null!;

    [Export] public Control Notice { get; set; } = null!;

    [Export] public Label NoticeLabel { get; set; } = null!;

    [Export] public Button TownButton { get; set; } = null!;

    [Export] public ConfirmPopup ReviveOfferPopup { get; set; } = null!;

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;

        localizer.Bind(NoticeLabel, Label.PropertyName.Text, BoatNoticeKey);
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
        Center.Visible = prompt.IsWindowOpen;

        if (!prompt.IsWindowOpen)
        {
            return;
        }

        _localizer.Bind(Frame.TitleLabel, Label.PropertyName.Text, prompt.IsOnBoat ? BoatTitleKey : LandTitleKey);
        _localizer.Bind(MessageLabel, Label.PropertyName.Text, prompt.IsOnBoat ? BoatTextKey : LandTextKey);
        _localizer.Bind(TownButton, Button.PropertyName.Text, prompt.IsOnBoat ? BoatButtonKey : LandButtonKey);

        Notice.Visible = prompt.IsOnBoat;
        TownButton.Disabled = prompt.IsTownRespawnSent;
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
