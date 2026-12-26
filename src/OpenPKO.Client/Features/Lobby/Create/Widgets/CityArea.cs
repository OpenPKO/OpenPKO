using Godot;

namespace OpenPKO.Client.Features.Lobby.Create.Widgets;

public partial class CityArea : Control
{
    private const float ZoomScale = 1.06f;

    private const double ZoomSeconds = 0.15;

    private const int ZoomedLayer = 10;

    private static readonly NodePath ScalePath = "scale";

    private readonly TextureRect _piece = new();

    private readonly CityHitBox _hitBox = new();

    private StartingCity? _city;

    private Vector2 _mapSize = Vector2.One;

    private bool _isHovered;

    private Tween? _zoomTween;

    [Signal]
    public delegate void ChosenEventHandler();

    [Signal]
    public delegate void PointedChangedEventHandler();

    public bool IsPointed => _isHovered || _hitBox.HasFocus();

    public bool IsZoomed { get; private set; }

    public Button HitBox => _hitBox;

    public TextureRect Piece => _piece;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;

        _piece.MouseFilter = MouseFilterEnum.Ignore;
        _piece.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        _piece.StretchMode = TextureRect.StretchModeEnum.Scale;

        _hitBox.ThemeTypeVariation = CityAreaStyle.CityArea;
        _hitBox.MouseDefaultCursorShape = CursorShape.PointingHand;
        _hitBox.Pressed += () => EmitSignal(SignalName.Chosen);
        _hitBox.MouseEntered += () => Hover(true);
        _hitBox.MouseExited += () => Hover(false);
        _hitBox.FocusEntered += ChangePointed;
        _hitBox.FocusExited += ChangePointed;

        AddChild(_piece);
        AddChild(_hitBox);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationResized)
        {
            Arrange();
        }
    }

    public void ShowCity(string cityName, StartingCity city, Vector2 mapSize)
    {
        _city = city;
        _mapSize = mapSize;
        _piece.Texture = GD.Load<Texture2D>(city.PiecePath);
        _hitBox.ShowShape(_piece.Texture);
        _hitBox.AccessibilityName = cityName;
        ZIndex = city.Layer;

        Arrange();
    }

    public void AllowChoice(bool isAllowed)
    {
        _hitBox.Disabled = !isAllowed;
        _hitBox.MouseFilter = isAllowed ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        _hitBox.FocusMode = isAllowed ? FocusModeEnum.All : FocusModeEnum.None;

        if (!isAllowed)
        {
            _isHovered = false;
        }
    }

    public void Zoom(bool isZoomed)
    {
        if (IsZoomed == isZoomed)
        {
            return;
        }

        IsZoomed = isZoomed;
        ZIndex = isZoomed ? ZoomedLayer : _city?.Layer ?? 0;

        _zoomTween?.Kill();
        _zoomTween = CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        _zoomTween.TweenProperty(_piece, ScalePath, Vector2.One * (isZoomed ? ZoomScale : 1f), ZoomSeconds);
    }

    private void Hover(bool isHovered)
    {
        _isHovered = isHovered;

        ChangePointed();
    }

    private void ChangePointed()
    {
        EmitSignal(SignalName.PointedChanged);
    }

    private void Arrange()
    {
        if (_city == null || _piece.Texture == null)
        {
            return;
        }

        var factor = Size / _mapSize;
        var position = _city.PiecePosition * factor;
        var size = _piece.Texture.GetSize() * factor;

        _piece.Position = position;
        _piece.Size = size;
        _piece.PivotOffset = size / 2f;
        _hitBox.Position = position;
        _hitBox.Size = size;
    }
}
