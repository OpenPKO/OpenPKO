using System.Globalization;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateLevelCircle : Control
{
    private const float AtlasToScreen = 1f / NameplateAtlas.LevelCircleScale;

    private Vector2 _centre;

    private Rect2 _circle = NameplateAtlas.LevelCircle;

    private int? _level;

    private string _levelText = string.Empty;

    public void SetCentre(Vector2 centre, Rect2 circle)
    {
        if (centre == _centre && circle == _circle)
        {
            return;
        }

        _centre = centre;
        _circle = circle;

        QueueRedraw();
    }

    public void SetLevel(int level)
    {
        if (level == _level)
        {
            return;
        }

        _level = level;
        _levelText = System.Math.Max(level, 0).ToString(CultureInfo.InvariantCulture);

        QueueRedraw();
    }

    public override void _Draw()
    {
        var atlas = (NameplateAtlasTexture)GetThemeIcon(NameplateStyle.AtlasName);

        DrawTextureRectRegion(atlas,
            new Rect2(_centre - NameplateAtlas.LevelCircleCentre, NameplateAtlas.LevelCircleSize), _circle);

        var width = 0f;

        foreach (var digit in _levelText)
        {
            width += atlas.Digits[digit - '0'].Advance;
        }

        var color = GetThemeColor(NameplateStyle.LevelName);
        var pen = new Vector2(_centre.X - (width * AtlasToScreen / 2f),
            _centre.Y + ((atlas.Ascent - atlas.Descent) * AtlasToScreen / 2f));

        foreach (var digit in _levelText)
        {
            var glyph = atlas.Digits[digit - '0'];

            DrawTextureRectRegion(atlas,
                new Rect2(pen + (glyph.Offset * AtlasToScreen), glyph.Region.Size * AtlasToScreen), glyph.Region,
                color);
            pen.X += glyph.Advance * AtlasToScreen;
        }
    }
}
