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

    private NameplateDrawing? _drawing;

    public void SetArea(Rect2 area)
    {
        if (area == _area)
        {
            return;
        }

        _area = area;

        QueueDrawingRedraw();
    }

    public void SetLevel(int level)
    {
        _levelText = System.Math.Max(level, 0).ToString(CultureInfo.InvariantCulture);

        QueueDrawingRedraw();
    }

    public float MeasureWidth(NameplateAtlasTexture? atlas)
    {
        if (atlas == null)
        {
            return MinimumWidth;
        }

        return Mathf.Max(MinimumWidth, Mathf.Ceil(MeasureTextWidth(atlas)) + (2f * TextPadding));
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            QueueDrawingRedraw();
        }
        else if (what == NotificationPredelete)
        {
            _drawing?.Free();
        }
    }

    private void QueueDrawingRedraw()
    {
        _drawing ??= new NameplateDrawing(this, 0, DrawCell);
        _drawing.QueueRedraw();
    }

    private void DrawCell(Rid item)
    {
        var atlas = (NameplateAtlasTexture)GetThemeIcon(NameplateStyle.AtlasName);

        NameplateAtlas.CellBox.Draw(item, atlas.GetRid(), _area, GetThemeColor(NameplateStyle.BackgroundName));

        var centre = _area.GetCenter();
        var color = GetThemeColor(NameplateStyle.LevelName);
        var pen = new Vector2(Mathf.Round(centre.X - (MeasureTextWidth(atlas) / 2f)),
            centre.Y + ((atlas.Ascent - atlas.Descent) * AtlasToScreen / 2f));

        foreach (var digit in _levelText)
        {
            var glyph = atlas.Digits[digit - '0'];

            RenderingServer.CanvasItemAddTextureRectRegion(item,
                new Rect2(pen + (glyph.Offset * AtlasToScreen), glyph.Region.Size * AtlasToScreen), atlas.GetRid(),
                glyph.Region, color);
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
