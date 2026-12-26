using System;
using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.UI;

public partial class RoundedRectStyleBox : StyleBox
{
    private const byte White = byte.MaxValue;

    private const float PixelCenter = 0.5f;

    private static readonly Dictionary<MaskKey, ImageTexture> Masks = [];

    [Export] public Color BackgroundColor { get; set; } = Colors.Transparent;

    [Export] public Color BorderColor { get; set; } = Colors.Transparent;

    [Export] public int BorderWidth { get; set; }

    [Export] public int CornerRadius { get; set; }

    [Export] public Color ShadowColor { get; set; } = Colors.Transparent;

    [Export] public int ShadowSize { get; set; }

    [Export] public Vector2 ShadowOffset { get; set; }

    private StyleBoxFlat? _shadow;

    public override void _Draw(Rid toCanvasItem, Rect2 rect)
    {
        var width = Mathf.RoundToInt(rect.Size.X);
        var height = Mathf.RoundToInt(rect.Size.Y);

        if (width <= 0 || height <= 0)
        {
            return;
        }

        var area = new Rect2(rect.Position.Round(), new Vector2(width, height));

        if (ShadowColor.A > 0f && ShadowSize > 0)
        {
            DrawShadow(toCanvasItem, area);
        }

        if (BackgroundColor.A > 0f)
        {
            DrawMask(toCanvasItem, area, new MaskKey(width, height, CornerRadius, 0), BackgroundColor);
        }

        if (BorderColor.A > 0f && BorderWidth > 0)
        {
            DrawMask(toCanvasItem, area, new MaskKey(width, height, CornerRadius, BorderWidth), BorderColor);
        }
    }

    private void DrawShadow(Rid toCanvasItem, Rect2 area)
    {
        _shadow ??= new StyleBoxFlat { BgColor = Colors.Transparent, CornerDetail = StyleBoxFactory.CornerDetail };
        _shadow.ShadowColor = ShadowColor;
        _shadow.ShadowSize = ShadowSize;
        _shadow.ShadowOffset = ShadowOffset;
        _shadow.SetCornerRadiusAll(CornerRadius);
        _shadow.Draw(toCanvasItem, area);
    }

    private static void DrawMask(Rid toCanvasItem, Rect2 area, MaskKey key, Color color)
    {
        RenderingServer.CanvasItemAddTextureRect(toCanvasItem, area, MaskOf(key).GetRid(), false, color);
    }

    private static ImageTexture MaskOf(MaskKey key)
    {
        if (Masks.TryGetValue(key, out var texture))
        {
            return texture;
        }

        var radius = Math.Clamp(key.CornerRadius, 0f, Math.Min(key.Width, key.Height) / 2f);
        var halfWidth = key.Width / 2f;
        var halfHeight = key.Height / 2f;
        var data = new byte[key.Width * key.Height * 2];

        for (var y = 0; y < key.Height; y++)
        {
            for (var x = 0; x < key.Width; x++)
            {
                var distance = DistanceToEdge(x + PixelCenter - halfWidth, y + PixelCenter - halfHeight, halfWidth,
                    halfHeight, radius);
                var coverage = key.BorderWidth > 0
                    ? CoverageOf(distance) - CoverageOf(distance + key.BorderWidth)
                    : CoverageOf(distance);
                var index = (y * key.Width + x) * 2;

                data[index] = White;
                data[index + 1] = (byte)MathF.Round(coverage * White);
            }
        }

        texture = ImageTexture.CreateFromImage(
            Image.CreateFromData(key.Width, key.Height, false, Image.Format.La8, data));
        Masks[key] = texture;

        return texture;
    }

    private static float DistanceToEdge(float x, float y, float halfWidth, float halfHeight, float radius)
    {
        var outsideX = MathF.Abs(x) - (halfWidth - radius);
        var outsideY = MathF.Abs(y) - (halfHeight - radius);
        var outside = MathF.Sqrt(MathF.Pow(MathF.Max(outsideX, 0f), 2) + MathF.Pow(MathF.Max(outsideY, 0f), 2));

        return outside + MathF.Min(MathF.Max(outsideX, outsideY), 0f) - radius;
    }

    private static float CoverageOf(float distance)
    {
        return Math.Clamp(PixelCenter - distance, 0f, 1f);
    }

    private record struct MaskKey(int Width, int Height, int CornerRadius, int BorderWidth);
}
