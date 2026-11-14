using System;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateBarGroup : Control
{
    private const float BarWidth = 96f;

    private const float RingInset = 8f;

    private const float FillStart = 12f;

    private const float TopMargin = 3f;

    private const float TeamBottomMargin = 3f;

    private const float BarSeparation = 3f;

    private const float EdgeWidth = 1f;

    private const float HighTierRatio = 0.5f;

    private const float LowTierRatio = 0.25f;

    private const double TrailHoldSeconds = 0.5;

    private const double TrailFollowSeconds = 0.8;

    private static readonly Bar HealthBar = new(new Rect2(RingInset, TopMargin, BarWidth,
        NameplateAtlas.HealthTrack.Region.Size.Y), NameplateAtlas.HealthTrack, NameplateAtlas.HealthEdge);

    private static readonly Bar ManaBar = new(new Rect2(RingInset, HealthBar.Area.End.Y + BarSeparation, BarWidth,
        NameplateAtlas.ManaTrack.Region.Size.Y), NameplateAtlas.ManaTrack, NameplateAtlas.ManaEdge);

    private static readonly Bar PlayerPlate = new(new Rect2(RingInset,
            NameplateStyle.LevelCircleRadius - (NameplateAtlas.PlayerPlate.Region.Size.Y / 2f), BarWidth,
            NameplateAtlas.PlayerPlate.Region.Size.Y).Grow(-EdgeWidth), NameplateAtlas.PlayerPlateInside,
        NameplateAtlas.PlayerPlate);

    private static readonly Bar MonsterPlate = new(new Rect2(0f, TopMargin, BarWidth,
        NameplateAtlas.MonsterPlate.Region.Size.Y).Grow(-EdgeWidth), NameplateAtlas.MonsterPlateInside,
        NameplateAtlas.MonsterPlate);

    private NameplateRelation? _relation;

    private bool _hasManaBar;

    private float _health;

    private float _trail;

    private float _trailStart;

    private double _trailElapsed;

    private float _mana;

    private BarColors _colors;

    private Rid _atlas;

    [Export] public Control Fills { get; set; } = null!;

    [Export] public NameplateLevelCircle LevelCircle { get; set; } = null!;


    private bool HasLevelCircle => _relation != NameplateRelation.Monster;

    public override void _Ready()
    {
        SetProcess(false);

        Fills.Draw += DrawFills;
    }

    public override void _Notification(int what)
    {
        if (what != NotificationThemeChanged)
        {
            return;
        }

        _atlas = GetThemeIcon(NameplateStyle.AtlasName).GetRid();
        _colors = new BarColors(
            GetThemeColor(NameplateStyle.TrackName),
            GetThemeColor(NameplateStyle.EdgeName),
            GetThemeColor(NameplateStyle.TrailName),
            GetThemeColor(NameplateStyle.HighName),
            GetThemeColor(NameplateStyle.MiddleName),
            GetThemeColor(NameplateStyle.LowName),
            GetThemeColor(NameplateStyle.ManaName));

        Fills.QueueRedraw();
    }

    public void ShowRelation(NameplateRelation relation, bool isLeader, bool hasManaBar)
    {
        if (relation != _relation || hasManaBar != _hasManaBar)
        {
            _relation = relation;
            _hasManaBar = hasManaBar;

            CustomMinimumSize = MeasureSize();
            LevelCircle.Visible = HasLevelCircle;

            QueueRedraw();
            Fills.QueueRedraw();
        }

        LevelCircle.SetCentre(MeasureLevelCircleCentre(), SelectLevelCircle(relation, isLeader));
    }

    public void SetLevel(int level)
    {
        LevelCircle.SetLevel(level);
    }

    public void ShowAmounts(float health, float mana)
    {
        if (health == _health && mana == _mana)
        {
            return;
        }

        var isHealthChanged = health != _health;

        _health = health;
        _mana = mana;

        if (isHealthChanged)
        {
            FollowTrail();
        }

        Fills.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        _trailElapsed += delta;

        var weight = (float)Math.Clamp((_trailElapsed - TrailHoldSeconds) / TrailFollowSeconds, 0.0, 1.0);

        if (weight <= 0f)
        {
            return;
        }

        _trail = Mathf.Lerp(_trailStart, _health, 1f - Mathf.Pow(1f - weight, 3f));

        if (weight >= 1f)
        {
            SetProcess(false);
        }

        Fills.QueueRedraw();
    }

    public override void _Draw()
    {
        if (_relation == null)
        {
            return;
        }

        var item = GetCanvasItem();

        if (_hasManaBar)
        {
            DrawTrack(item, HealthBar);
            DrawTrack(item, ManaBar);
        }
        else
        {
            DrawTrack(item, HasLevelCircle ? PlayerPlate : MonsterPlate);
        }
    }

    private static Rect2 SelectLevelCircle(NameplateRelation relation, bool isLeader)
    {
        if (isLeader)
        {
            return NameplateAtlas.LeaderLevelCircle;
        }

        return relation == NameplateRelation.Enemy ? NameplateAtlas.EnemyLevelCircle : NameplateAtlas.LevelCircle;
    }

    private static float MeasureFill(float ratio, float width, bool startsUnderRing)
    {
        if (ratio <= 0f)
        {
            return 0f;
        }

        return Mathf.Round(startsUnderRing ? FillStart + ((width - FillStart) * ratio) : width * ratio);
    }

    private static void DrawCapsule(Rid item, Rid atlas, Rect2 rect, NameplateAtlas.AtlasCapsule capsule,
        Color color)
    {
        var margin = new Vector2(capsule.PaddedMargin, 0f);

        RenderingServer.CanvasItemAddNinePatch(item, NameplateAtlas.AtlasCapsule.Pad(rect), capsule.PaddedRegion,
            atlas, margin, margin,
            RenderingServer.NinePatchAxisMode.Stretch, RenderingServer.NinePatchAxisMode.Stretch, true, color);
    }

    private static void DrawSquareEnd(Rid item, Rid atlas, Rect2 rect, NameplateAtlas.AtlasCapsule capsule,
        Color color)
    {
        var region = capsule.Region;
        var paddedRect = NameplateAtlas.AtlasCapsule.PadLeft(rect);

        if (rect.Size.X <= capsule.Margin)
        {
            RenderingServer.CanvasItemAddTextureRectRegion(item, paddedRect, atlas,
                NameplateAtlas.AtlasCapsule.PadLeft(new Rect2(region.Position, rect.Size)), color);

            return;
        }

        RenderingServer.CanvasItemAddNinePatch(item, paddedRect,
            NameplateAtlas.AtlasCapsule.PadLeft(new Rect2(region.Position, capsule.Margin + 1, region.Size.Y)), atlas,
            new Vector2(capsule.PaddedMargin, 0f), Vector2.Zero,
            RenderingServer.NinePatchAxisMode.Stretch, RenderingServer.NinePatchAxisMode.Stretch, true, color);
    }

    private Vector2 MeasureSize()
    {
        if (_hasManaBar)
        {
            return new Vector2(RingInset + BarWidth, ManaBar.Area.End.Y + TeamBottomMargin);
        }

        return HasLevelCircle
            ? new Vector2(RingInset + BarWidth, 2f * NameplateStyle.LevelCircleRadius)
            : new Vector2(BarWidth, MonsterPlate.Area.End.Y + EdgeWidth);
    }

    private Vector2 MeasureLevelCircleCentre()
    {
        var centreY = _hasManaBar
            ? (HealthBar.Area.Position.Y + ManaBar.Area.End.Y) / 2f
            : NameplateStyle.LevelCircleRadius;

        return new Vector2(NameplateStyle.LevelCircleRadius, centreY);
    }

    private void DrawTrack(Rid item, Bar bar)
    {
        DrawCapsule(item, _atlas, bar.Area.Grow(EdgeWidth), bar.Edge, _colors.Edge);
        DrawCapsule(item, _atlas, bar.Area, bar.Track, _colors.Track);
    }

    private void DrawFills()
    {
        if (_relation == null)
        {
            return;
        }

        var item = Fills.GetCanvasItem();

        if (_hasManaBar)
        {
            if (_trail > _health)
            {
                DrawRoundSpan(item, HealthBar, _trail, _colors.Trail);
            }

            DrawRoundSpan(item, HealthBar, _health, SelectTierColor());
            DrawRoundSpan(item, ManaBar, _mana, _colors.Mana);

            return;
        }

        var plate = HasLevelCircle ? PlayerPlate : MonsterPlate;

        if (_trail > _health)
        {
            DrawSquareSpan(item, plate, _trail, _colors.Trail);
        }

        DrawSquareSpan(item, plate, _health, SelectTierColor());
    }

    private void DrawRoundSpan(Rid item, Bar bar, float ratio, Color color)
    {
        var width = MeasureFill(ratio, bar.Area.Size.X, true);

        if (width > 0f)
        {
            DrawCapsule(item, _atlas, new Rect2(bar.Area.Position, width, bar.Area.Size.Y), bar.Track, color);
        }
    }

    private void DrawSquareSpan(Rid item, Bar plate, float ratio, Color color)
    {
        var width = MeasureFill(ratio, plate.Area.Size.X, HasLevelCircle);

        if (width <= 0f)
        {
            return;
        }

        var span = new Rect2(plate.Area.Position, width, plate.Area.Size.Y);

        if (span.End.X > plate.Area.End.X - plate.Track.Margin)
        {
            DrawCapsule(item, _atlas, span, plate.Track, color);
        }
        else
        {
            DrawSquareEnd(item, _atlas, span, plate.Track, color);
        }
    }

    private Color SelectTierColor()
    {
        if (_relation == NameplateRelation.Monster)
        {
            return _colors.Low;
        }

        return _health > HighTierRatio ? _colors.High
            : _health > LowTierRatio ? _colors.Middle
            : _colors.Low;
    }

    private void FollowTrail()
    {
        if (_health >= _trail || !IsInsideTree())
        {
            _trail = _health;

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
        Color Mana);

    private record Bar(Rect2 Area, NameplateAtlas.AtlasCapsule Track, NameplateAtlas.AtlasCapsule Edge);
}
