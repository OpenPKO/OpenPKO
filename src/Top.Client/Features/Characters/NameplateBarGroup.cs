using System;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateBarGroup : Control
{
    private const float TopMargin = 2f;


    private const float EdgeWidth = 1f;

    private const float HealthHeight = 9f;

    private const float ManaHeight = 3f;

    private const float MonsterHealthHeight = 4f;

    private const float LevelCellOverlap = 4f;

    private const float FillStart = LevelCellOverlap - EdgeWidth;

    private const float HealthWidth = 85f;



    private const float MonsterHealthWidth = 82f;


    private const float HighTierRatio = 0.5f;

    private const float LowTierRatio = 0.25f;

    private const double TrailHoldSeconds = 0.5;

    private const double TrailFollowSeconds = 0.8;

    private NameplateRelation? _relation;

    private bool _hasManaBar;

    private int? _level;

    private Layout? _layout;

    private float _health;

    private float _trail;

    private float _trailStart;

    private double _trailElapsed;

    private float _mana;

    private BarColors _colors;

    private NameplateAtlasTexture? _atlas;

    [Export] public Control Fills { get; set; } = null!;

    [Export] public NameplateLevelCell LevelCell { get; set; } = null!;

    private bool HasLevelCell => _relation is not (NameplateRelation.Monster or NameplateRelation.Resource);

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

        _atlas = (NameplateAtlasTexture)GetThemeIcon(NameplateStyle.AtlasName);
        _colors = new BarColors(
            GetThemeColor(NameplateStyle.TrackName),
            GetThemeColor(NameplateStyle.EdgeName),
            GetThemeColor(NameplateStyle.TrailName),
            GetThemeColor(NameplateStyle.HighName),
            GetThemeColor(NameplateStyle.MiddleName),
            GetThemeColor(NameplateStyle.LowName),
            GetThemeColor(NameplateStyle.ManaName),
            GetThemeColor(NameplateStyle.ResourceName));

        Arrange();
    }

    public void ShowRelation(NameplateRelation relation, bool hasManaBar)
    {
        if (relation == _relation && hasManaBar == _hasManaBar)
        {
            return;
        }

        _relation = relation;
        _hasManaBar = hasManaBar;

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
        if (_layout == null || _atlas == null)
        {
            return;
        }

        var item = GetCanvasItem();
        var atlas = _atlas.GetRid();

        _layout.Shape.Draw(item, atlas, _layout.Box, _colors.Edge);
        _layout.Health.Shape.Draw(item, atlas, _layout.Health.Area, _colors.Track);
        _layout.Mana?.Shape.Draw(item, atlas, _layout.Mana.Area, _colors.Track);
    }

    private Layout ArrangeMonster()
    {
        var box = new Rect2(0f, TopMargin, MonsterHealthWidth + (2f * EdgeWidth),
            MonsterHealthHeight + (2f * EdgeWidth));

        return new Layout(box, NameplateAtlas.SmallBox, new Bar(box.Grow(-EdgeWidth), NameplateAtlas.SmallInside),
            null);
    }

    private Layout ArrangeWithLevelCell()
    {
        var cellWidth = LevelCell.MeasureWidth(_atlas);
        var insideHeight = _hasManaBar ? HealthHeight + EdgeWidth + ManaHeight : HealthHeight;
        var box = new Rect2(cellWidth - LevelCellOverlap,
            TopMargin + ((NameplateLevelCell.Height - insideHeight) / 2f) - EdgeWidth,
            HealthWidth + (2f * EdgeWidth), insideHeight + (2f * EdgeWidth));
        var inside = box.Position + new Vector2(EdgeWidth, EdgeWidth);
        var health = new Bar(new Rect2(inside, HealthWidth, HealthHeight),
            _hasManaBar ? NameplateAtlas.TopInside : NameplateAtlas.Inside);
        var mana = _hasManaBar
            ? new Bar(new Rect2(inside.X, inside.Y + HealthHeight + EdgeWidth, HealthWidth, ManaHeight),
                NameplateAtlas.BottomInside)
            : null;

        LevelCell.SetArea(new Rect2(0f, TopMargin, cellWidth, NameplateLevelCell.Height));

        return new Layout(box, NameplateAtlas.Box, health, mana);
    }

    private void Arrange()
    {
        if (_relation == null)
        {
            return;
        }

        _layout = HasLevelCell ? ArrangeWithLevelCell() : ArrangeMonster();

        CustomMinimumSize = new Vector2(_layout.Box.End.X,
            HasLevelCell ? TopMargin + NameplateLevelCell.Height : _layout.Box.End.Y);

        QueueRedraw();
        Fills.QueueRedraw();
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

    private void DrawFills()
    {
        if (_layout == null || _atlas == null)
        {
            return;
        }

        var item = Fills.GetCanvasItem();

        if (_trail > _health)
        {
            DrawSpan(item, _layout.Health, _trail, _colors.Trail);
        }

        DrawSpan(item, _layout.Health, _health, SelectTierColor());

        if (_layout.Mana != null)
        {
            DrawSpan(item, _layout.Mana, _mana, _colors.Mana);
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
        Color Mana,
        Color Resource);

    private record Bar(Rect2 Area, NameplateAtlas.AtlasBox Shape);

    private record Layout(Rect2 Box, NameplateAtlas.AtlasBox Shape, Bar Health, Bar? Mana);
}
