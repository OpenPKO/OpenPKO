using System.Globalization;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateLevelCell : Control
{
    public const float Height = 17f;

    private const float AtlasToScreen = 1f / NameplateAtlas.DigitScale;

    private const float MinimumWidth = 20f;

    private const float TextPadding = 3f;

    private Rect2 _area;

    private string _levelText = string.Empty;

    public void SetArea(Rect2 area)
    {
        if (area == _area)
        {
            return;
        }

        _area = area;

        QueueRedraw();
    }

    public void SetLevel(int level)
    {
        _levelText = System.Math.Max(level, 0).ToString(CultureInfo.InvariantCulture);

        QueueRedraw();
    }

    public float MeasureWidth(NameplateAtlasTexture? atlas)
    {
        if (atlas == null)
        {
            return MinimumWidth;
        }

        return Mathf.Max(MinimumWidth, Mathf.Ceil(MeasureTextWidth(atlas)) + (2f * TextPadding));
    }

    public override void _Draw()
    {
        var atlas = (NameplateAtlasTexture)GetThemeIcon(NameplateStyle.AtlasName);

        NameplateAtlas.CellBox.Draw(GetCanvasItem(), atlas.GetRid(), _area,
            GetThemeColor(NameplateStyle.BackgroundName));

        var centre = _area.GetCenter();
        var color = GetThemeColor(NameplateStyle.LevelName);
        var pen = new Vector2(Mathf.Round(centre.X - (MeasureTextWidth(atlas) / 2f)),
            centre.Y + ((atlas.Ascent - atlas.Descent) * AtlasToScreen / 2f));

        foreach (var digit in _levelText)
        {
            var glyph = atlas.Digits[digit - '0'];

            DrawTextureRectRegion(atlas,
                new Rect2(pen + (glyph.Offset * AtlasToScreen), glyph.Region.Size * AtlasToScreen), glyph.Region,
                color);
            pen.X += glyph.Advance * AtlasToScreen;
        }
    }

    private float MeasureTextWidth(NameplateAtlasTexture atlas)
    {
        var width = 0f;

        foreach (var digit in _levelText)
        {
            width += atlas.Digits[digit - '0'].Advance;
        }

        return width * AtlasToScreen;
    }
}
