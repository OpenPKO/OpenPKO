using System;
using Godot;

namespace OpenPKO.Client.Features.Characters;

public partial class NameplateBarGroup : Control
{
    private const float TopMargin = 2f;


    private const float EdgeWidth = 1f;

    private const float HpHeight = 9f;

    private const float SpHeight = 3f;

    private const float MonsterHpHeight = 4f;

    private const float LevelCellOverlap = 4f;

    private const float FillStart = LevelCellOverlap - EdgeWidth;

    private const float HpWidth = 85f;



    private const float MonsterHpWidth = 82f;


    private const float HighTierRatio = 0.5f;

    private const float LowTierRatio = 0.25f;

    private const int BackgroundDrawIndex = -1;

    private const int ForegroundDrawIndex = 0;

    private const double TrailHoldSeconds = 0.5;

    private const double TrailFollowSeconds = 0.8;

    private NameplateRelation? _relation;

    private bool _hasSpBar;

    private int? _level;

    private Layout? _layout;

    private float _hp;

    private float _trail;

    private float _trailStart;

    private double _trailElapsed;

    private float _sp;

    private BarColors _colors;

    private NameplateAtlasTexture? _atlas;

    private float _arrangedDigitScale;

    private NameplateDrawing? _background;

    private NameplateDrawing? _foreground;

    [Export] public Control Foreground { get; set; } = null!;

    [Export] public NameplateLevelCell LevelCell { get; set; } = null!;

    private bool HasLevelCell => _relation is not (NameplateRelation.Monster or NameplateRelation.Resource);

    public override void _EnterTree()
    {
        GetViewport().SizeChanged += BakeAtlasDigits;
    }

    public override void _ExitTree()
    {
        GetViewport().SizeChanged -= BakeAtlasDigits;
    }

    public override void _Ready()
    {
        SetProcess(false);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            _background?.Free();
            _foreground?.Free();

            return;
        }

        if (what != NotificationThemeChanged)
        {
            return;
        }

        _atlas = (NameplateAtlasTexture)GetThemeIcon(NameplateStyle.AtlasName);

        if (IsInsideTree())
        {
            _atlas.BakeDigits(GetWindow().ContentScaleFactor);
        }

        _colors = new BarColors(
            GetThemeColor(NameplateStyle.TrackName),
            GetThemeColor(NameplateStyle.EdgeName),
            GetThemeColor(NameplateStyle.TrailName),
            GetThemeColor(NameplateStyle.HighName),
            GetThemeColor(NameplateStyle.MiddleName),
            GetThemeColor(NameplateStyle.LowName),
            GetThemeColor(NameplateStyle.SpName),
            GetThemeColor(NameplateStyle.ResourceName));

        Arrange();
    }

    public void ShowRelation(NameplateRelation relation, bool hasSpBar)
    {
        if (relation == _relation && hasSpBar == _hasSpBar)
        {
            return;
        }

        _relation = relation;
        _hasSpBar = hasSpBar;

        LevelCell.Visible = HasLevelCell;

        Arrange();
    }

    public void SetLevel(int level)
    {
        if (level == _level)
        {
            return;
        }

        _level = level;
        LevelCell.SetLevel(level);

        Arrange();
    }

    public void ShowAmounts(float hp, float sp)
    {
        if (hp == _hp && sp == _sp)
        {
            return;
        }

        var isHpChanged = hp != _hp;

        _hp = hp;
        _sp = sp;

        if (isHpChanged)
        {
            FollowTrail();
        }

        QueueForegroundRedraw();
    }

    public override void _Process(double delta)
    {
        _trailElapsed += delta;

        var weight = (float)Math.Clamp((_trailElapsed - TrailHoldSeconds) / TrailFollowSeconds, 0.0, 1.0);

        if (weight <= 0f)
        {
            return;
        }

        _trail = Mathf.Lerp(_trailStart, _hp, 1f - Mathf.Pow(1f - weight, 3f));

        if (weight >= 1f)
        {
            SetProcess(false);
        }

        QueueForegroundRedraw();
    }

    private void QueueBackgroundRedraw()
    {
        _background ??= new NameplateDrawing(this, BackgroundDrawIndex, DrawBackground);
        _background.QueueRedraw();
    }

    private void QueueForegroundRedraw()
    {
        _foreground ??= new NameplateDrawing(Foreground, ForegroundDrawIndex, DrawForeground);
        _foreground.QueueRedraw();
    }

    private void DrawBackground(Rid item)
    {
        if (_layout == null || _atlas == null)
        {
            return;
        }

        var atlas = _atlas.GetRid();

        _layout.Shape.Draw(item, atlas, _layout.Box, _colors.Edge);
        _layout.Hp.Shape.Draw(item, atlas, _layout.Hp.Area, _colors.Track);
        _layout.Sp?.Shape.Draw(item, atlas, _layout.Sp.Area, _colors.Track);
    }

    private Layout ArrangeMonster()
    {
        var box = new Rect2(0f, TopMargin, MonsterHpWidth + (2f * EdgeWidth),
            MonsterHpHeight + (2f * EdgeWidth));

        return new Layout(box, NameplateAtlas.SmallBox, new Bar(box.Grow(-EdgeWidth), NameplateAtlas.SmallInside),
            null);
    }

    private Layout ArrangeWithLevelCell()
    {
        var cellWidth = LevelCell.MeasureWidth(_atlas);
        var insideHeight = _hasSpBar ? HpHeight + EdgeWidth + SpHeight : HpHeight;
        var box = new Rect2(cellWidth - LevelCellOverlap,
            TopMargin + ((NameplateLevelCell.Height - insideHeight) / 2f) - EdgeWidth,
            HpWidth + (2f * EdgeWidth), insideHeight + (2f * EdgeWidth));
        var inside = box.Position + new Vector2(EdgeWidth, EdgeWidth);
        var hp = new Bar(new Rect2(inside, HpWidth, HpHeight),
            _hasSpBar ? NameplateAtlas.TopInside : NameplateAtlas.Inside);
        var sp = _hasSpBar
            ? new Bar(new Rect2(inside.X, inside.Y + HpHeight + EdgeWidth, HpWidth, SpHeight),
                NameplateAtlas.BottomInside)
            : null;

        LevelCell.SetArea(new Rect2(0f, TopMargin, cellWidth, NameplateLevelCell.Height));

        return new Layout(box, NameplateAtlas.Box, hp, sp);
    }

    private void BakeAtlasDigits()
    {
        if (_atlas == null)
        {
            return;
        }

        _atlas.BakeDigits(GetWindow().ContentScaleFactor);

        if (_atlas.DigitScale == _arrangedDigitScale)
        {
            return;
        }

        Arrange();
        LevelCell.QueueDrawingRedraw();
    }

    private void Arrange()
    {
        _arrangedDigitScale = _atlas?.DigitScale ?? 0f;

        if (_relation == null)
        {
            return;
        }

        _layout = HasLevelCell ? ArrangeWithLevelCell() : ArrangeMonster();

        CustomMinimumSize = new Vector2(_layout.Box.End.X,
            HasLevelCell ? TopMargin + NameplateLevelCell.Height : _layout.Box.End.Y);

        QueueBackgroundRedraw();
        QueueForegroundRedraw();
    }

    private float MeasureFill(float ratio, Bar bar)
    {
        if (ratio <= 0f)
        {
            return 0f;
        }

        var width = bar.Area.Size.X;
        var fill = HasLevelCell ? FillStart + ((width - FillStart) * ratio) : width * ratio;

        return Mathf.Max(Mathf.Round(fill), bar.Shape.Radius + 1);
    }

    private void DrawForeground(Rid item)
    {
        if (_layout == null || _atlas == null)
        {
            return;
        }

        if (_trail > _hp)
        {
            DrawSpan(item, _layout.Hp, _trail, _colors.Trail);
        }

        DrawSpan(item, _layout.Hp, _hp, SelectTierColor());

        if (_layout.Sp != null)
        {
            DrawSpan(item, _layout.Sp, _sp, _colors.Sp);
        }
    }

    private void DrawSpan(Rid item, Bar bar, float ratio, Color color)
    {
        var width = MeasureFill(ratio, bar);

        if (width <= 0f)
        {
            return;
        }

        var span = new Rect2(bar.Area.Position, width, bar.Area.Size.Y);
        var atlas = _atlas!.GetRid();

        if (span.End.X > bar.Area.End.X - bar.Shape.Radius)
        {
            bar.Shape.Draw(item, atlas, span, color);
        }
        else
        {
            bar.Shape.DrawSquareEnd(item, atlas, span, color);
        }
    }

    private Color SelectTierColor()
    {
        if (_relation == NameplateRelation.Monster)
        {
            return _colors.Low;
        }

        if (_relation == NameplateRelation.Resource)
        {
            return _colors.Resource;
        }

        return _hp > HighTierRatio ? _colors.High
            : _hp > LowTierRatio ? _colors.Middle
            : _colors.Low;
    }

    private void FollowTrail()
    {
        if (_hp >= _trail || !IsInsideTree())
        {
            _trail = _hp;

            SetProcess(false);

            return;
        }

        _trailStart = _trail;
        _trailElapsed = 0.0;

        SetProcess(true);
    }

    private record struct BarColors(
        Color Track,
        Color Edge,
        Color Trail,
        Color High,
        Color Middle,
        Color Low,
        Color Sp,
        Color Resource);

    private record Bar(Rect2 Area, NameplateAtlas.AtlasBox Shape);

    private record Layout(Rect2 Box, NameplateAtlas.AtlasBox Shape, Bar Hp, Bar? Sp);
}
