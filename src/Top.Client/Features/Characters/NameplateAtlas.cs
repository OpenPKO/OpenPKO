using System;
using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.Characters;

public static class NameplateAtlas
{
    public const int DigitScale = 2;

    public static readonly AtlasBox Box = AtlasBox.Rounded(0, 4, true, true);

    public static readonly AtlasBox SmallBox = AtlasBox.Rounded(Box, 2, true, true);

    public static readonly AtlasBox Inside = AtlasBox.Rounded(SmallBox, 3, true, true);

    public static readonly AtlasBox TopInside = AtlasBox.Rounded(Inside, 3, true, false);

    public static readonly AtlasBox BottomInside = AtlasBox.Rounded(TopInside, 3, false, true);

    public static readonly AtlasBox SmallInside = AtlasBox.Rounded(BottomInside, 2, true, true);

    public static readonly AtlasBox CellBox = AtlasBox.Rounded(SmallInside, 3, true, true);

    private const string LevelDigits = "0123456789";

    private const int BoxScale = 2;

    private const int Padding = 1;

    private const int Gap = 1;

    private const int Samples = 4;

    private static readonly AtlasBox[] Boxes = [Box, SmallBox, Inside, TopInside, BottomInside, SmallInside, CellBox];

    public static NameplateAtlasTexture Create(Font levelFont, int levelFontSize)
    {
        var fontSize = levelFontSize * DigitScale;
        var glyphs = ShapeDigits(levelFont, fontSize);
        var digitStart = (int)CellBox.PaddedRegion.End.X + Gap;
        var width = digitStart;
        var height = (int)Box.PaddedRegion.End.Y;

        foreach (var glyph in glyphs)
        {
            width += Gap + (int)glyph.Source.Size.X;
            height = Math.Max(height, (int)glyph.Source.Size.Y);
        }

        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);

        foreach (var box in Boxes)
        {
            PaintBox(image, box);
        }

        var texture = new NameplateAtlasTexture
        {
            Digits = CopyDigits(image, glyphs, digitStart),
            Ascent = levelFont.GetAscent(fontSize),
            Descent = levelFont.GetDescent(fontSize)
        };

        texture.SetImage(image);

        return texture;
    }

    private static List<DigitGlyph> ShapeDigits(Font font, int fontSize)
    {
        var textServer = TextServerManager.GetPrimaryInterface();
        var line = new TextLine();
        var glyphs = new List<DigitGlyph>(LevelDigits.Length);

        line.AddString(LevelDigits, font, fontSize);

        foreach (var shaped in textServer.ShapedTextGetGlyphs(line.GetRid()))
        {
            var fontRid = shaped["font_rid"].AsRid();
            var index = shaped["index"].AsInt64();
            var size = new Vector2I(shaped["font_size"].AsInt32(), 0);

            textServer.FontRenderGlyph(fontRid, size, index);

            var page = textServer.FontGetTextureImage(fontRid, size,
                (int)textServer.FontGetGlyphTextureIdx(fontRid, size, index));

            glyphs.Add(new DigitGlyph(page, textServer.FontGetGlyphUVRect(fontRid, size, index),
                textServer.FontGetGlyphOffset(fontRid, size, index), shaped["advance"].AsSingle()));
        }

        return glyphs;
    }

    private static NameplateAtlasTexture.LevelDigit[] CopyDigits(Image image, List<DigitGlyph> glyphs, int x)
    {
        var digits = new NameplateAtlasTexture.LevelDigit[glyphs.Count];

        for (var digit = 0; digit < glyphs.Count; digit++)
        {
            var glyph = glyphs[digit];
            var source = glyph.Source;

            for (var y = 0; y < (int)source.Size.Y; y++)
            {
                for (var column = 0; column < (int)source.Size.X; column++)
                {
                    var alpha = glyph.Page.GetPixel((int)source.Position.X + column, (int)source.Position.Y + y).A;

                    image.SetPixel(x + column, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            digits[digit] = new NameplateAtlasTexture.LevelDigit(new Rect2(x, 0f, source.Size), glyph.Offset,
                glyph.Advance);
            x += (int)source.Size.X + Gap;
        }

        return digits;
    }

    private static void PaintBox(Image image, AtlasBox box)
    {
        var region = box.Region;

        for (var y = 0; y < (int)region.Size.Y; y++)
        {
            for (var x = 0; x < (int)region.Size.X; x++)
            {
                image.SetPixel((int)region.Position.X + x, (int)region.Position.Y + y,
                    new Color(1f, 1f, 1f, MeasureCoverage(x, y, point => IsInBox(point / BoxScale, box))));
            }
        }
    }

    private static float MeasureCoverage(int x, int y, Func<Vector2, bool> isInside)
    {
        var inside = 0;

        for (var sampleY = 0; sampleY < Samples; sampleY++)
        {
            for (var sampleX = 0; sampleX < Samples; sampleX++)
            {
                if (isInside(new Vector2(x + ((sampleX + 0.5f) / Samples), y + ((sampleY + 0.5f) / Samples))))
                {
                    inside++;
                }
            }
        }

        return (float)inside / (Samples * Samples);
    }

    private static bool IsInBox(Vector2 point, AtlasBox box)
    {
        var size = box.Region.Size / BoxScale;
        var radius = box.Radius;
        var cornerX = Mathf.Max(Mathf.Max(radius - point.X, point.X - (size.X - radius)), 0f);
        var cornerY = Mathf.Max(box.IsTopRounded ? radius - point.Y : 0f,
            box.IsBottomRounded ? point.Y - (size.Y - radius) : 0f);

        return cornerX <= 0f || cornerY <= 0f || (cornerX * cornerX) + (cornerY * cornerY) <= radius * radius;
    }

    private record DigitGlyph(Image Page, Rect2 Source, Vector2 Offset, float Advance);

    public record AtlasBox(Rect2 Region, int Radius, bool IsTopRounded, bool IsBottomRounded)
    {
        public Rect2 PaddedRegion => Region.Grow(Padding * BoxScale);

        public void Draw(Rid item, Rid atlas, Rect2 rect, Color color)
        {
            DrawSlices(item, atlas, rect, color, true);
        }

        public void DrawSquareEnd(Rid item, Rid atlas, Rect2 rect, Color color)
        {
            DrawSlices(item, atlas, rect, color, false);
        }

        private void DrawSlices(Rid item, Rid atlas, Rect2 rect, Color color, bool isEndRounded)
        {
            var side = Radius + Padding;
            var top = (IsTopRounded ? Radius : 0) + Padding;
            var bottom = (IsBottomRounded ? Radius : 0) + Padding;
            var end = isEndRounded ? side : 0;
            var target = rect.GrowIndividual(Padding, Padding, isEndRounded ? Padding : 0f, Padding);
            var source = PaddedRegion;
            var sourceEnd = isEndRounded ? source.End.X : source.Position.X + ((side + 1) * BoxScale);
            float[] targetColumns = [target.Position.X, target.Position.X + side, target.End.X - end, target.End.X];
            float[] targetRows = [target.Position.Y, target.Position.Y + top, target.End.Y - bottom, target.End.Y];
            float[] sourceColumns =
                [source.Position.X, source.Position.X + (side * BoxScale), sourceEnd - (end * BoxScale), sourceEnd];
            float[] sourceRows =
            [
                source.Position.Y, source.Position.Y + (top * BoxScale), source.End.Y - (bottom * BoxScale),
                source.End.Y
            ];

            for (var row = 0; row < 3; row++)
            {
                for (var column = 0; column < 3; column++)
                {
                    var width = targetColumns[column + 1] - targetColumns[column];
                    var height = targetRows[row + 1] - targetRows[row];

                    if (width <= 0f || height <= 0f)
                    {
                        continue;
                    }

                    RenderingServer.CanvasItemAddTextureRectRegion(item,
                        new Rect2(targetColumns[column], targetRows[row], width, height), atlas,
                        new Rect2(sourceColumns[column], sourceRows[row],
                            sourceColumns[column + 1] - sourceColumns[column], sourceRows[row + 1] - sourceRows[row]),
                        color, false, true);
                }
            }
        }

        public static AtlasBox Rounded(AtlasBox previous, int radius, bool isTopRounded, bool isBottomRounded)
        {
            return Rounded((int)previous.PaddedRegion.End.X + Gap, radius, isTopRounded, isBottomRounded);
        }

        public static AtlasBox Rounded(int x, int radius, bool isTopRounded, bool isBottomRounded)
        {
            var size = ((2 * radius) + 1) * BoxScale;
            var padding = Padding * BoxScale;

            return new AtlasBox(new Rect2(x + padding, padding, size, size), radius, isTopRounded, isBottomRounded);
        }
    }
}
