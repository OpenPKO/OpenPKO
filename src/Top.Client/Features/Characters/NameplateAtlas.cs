using System;
using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.Characters;

public static class NameplateAtlas
{
    public const int LevelCircleScale = 2;

    public static readonly AtlasCapsule HealthTrack = AtlasCapsule.Filled(0, 8);

    public static readonly AtlasCapsule HealthEdge = AtlasCapsule.Ring(HealthTrack, 8);

    public static readonly AtlasCapsule ManaTrack = AtlasCapsule.Filled(HealthEdge, 5);

    public static readonly AtlasCapsule ManaEdge = AtlasCapsule.Ring(ManaTrack, 5);

    public static readonly AtlasCapsule PlayerPlate = AtlasCapsule.Filled(ManaEdge, 10);

    public static readonly AtlasCapsule PlayerPlateInside = AtlasCapsule.Filled(PlayerPlate, 8);

    public static readonly AtlasCapsule MonsterPlate = AtlasCapsule.Filled(PlayerPlateInside, 6);

    public static readonly AtlasCapsule MonsterPlateInside = AtlasCapsule.Filled(MonsterPlate, 4);

    public static readonly Vector2 LevelCircleCentre = new(LevelCircleExtent, LevelCircleExtent);

    public static readonly Vector2 LevelCircleSize = new(2 * LevelCircleExtent, (2 * LevelCircleExtent) + ShadowOffset);

    public static readonly Rect2 LevelCircle = new(MonsterPlateInside.Region.End.X + Padding + Gap, 0f,
        LevelCircleSize * LevelCircleScale);

    public static readonly Rect2 LeaderLevelCircle = new(LevelCircle.End.X + Gap, 0f, LevelCircleSize * LevelCircleScale);

    public static readonly Rect2 EnemyLevelCircle = new(LeaderLevelCircle.End.X + Gap, 0f,
        LevelCircleSize * LevelCircleScale);

    private const string LevelDigits = "0123456789";

    private const int Padding = 1;

    private const int Gap = 1;

    private const int Samples = 4;

    private const float HaloRadius = NameplateStyle.LevelCircleRadius + 1.5f;

    private const float DiscRadius = NameplateStyle.LevelCircleRadius - 1.5f;

    private const float ShadowOffset = 2f;

    private const float ShadowSize = 4f;

    private const int LevelCircleExtent = NameplateStyle.LevelCircleRadius + 6;

    private static readonly AtlasCapsule[] Capsules =
    [
        HealthTrack, HealthEdge, ManaTrack, ManaEdge, PlayerPlate, PlayerPlateInside, MonsterPlate, MonsterPlateInside
    ];

    public static NameplateAtlasTexture Create(LevelCircleColors normal, LevelCircleColors leader,
        LevelCircleColors enemy, Font levelFont, int levelFontSize)
    {
        var fontSize = levelFontSize * LevelCircleScale;
        var glyphs = ShapeDigits(levelFont, fontSize);
        var width = (int)EnemyLevelCircle.End.X;

        foreach (var glyph in glyphs)
        {
            width += Gap + (int)glyph.Source.Size.X;
        }

        var image = Image.CreateEmpty(width, (int)EnemyLevelCircle.End.Y, false, Image.Format.Rgba8);

        foreach (var capsule in Capsules)
        {
            PaintCapsule(image, capsule);
        }

        PaintLevelCircle(image, LevelCircle, normal);
        PaintLevelCircle(image, LeaderLevelCircle, leader);
        PaintLevelCircle(image, EnemyLevelCircle, enemy);

        var texture = new NameplateAtlasTexture
        {
            Digits = CopyDigits(image, glyphs, (int)EnemyLevelCircle.End.X + Gap),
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

    private static void PaintCapsule(Image image, AtlasCapsule capsule)
    {
        var region = capsule.Region;

        for (var y = 0; y < (int)region.Size.Y; y++)
        {
            for (var x = 0; x < (int)region.Size.X; x++)
            {
                var coverage = MeasureCoverage(x, y, 1f, point => IsInCapsule(point, region.Size));

                if (capsule.IsRing)
                {
                    coverage -= MeasureCoverage(x, y, 1f,
                        point => IsInCapsule(point - Vector2.One, region.Size - (2f * Vector2.One)));
                }

                image.SetPixel((int)region.Position.X + x, (int)region.Position.Y + y,
                    new Color(1f, 1f, 1f, Mathf.Max(coverage, 0f)));
            }
        }
    }

    private static void PaintLevelCircle(Image image, Rect2 region, LevelCircleColors colors)
    {
        const float scale = LevelCircleScale;

        var centre = LevelCircleCentre;
        var shadowCentre = centre + new Vector2(0f, ShadowOffset);

        for (var y = 0; y < (int)region.Size.Y; y++)
        {
            for (var x = 0; x < (int)region.Size.X; x++)
            {
                var point = (new Vector2(x, y) + new Vector2(0.5f, 0.5f)) / scale;
                var shadowDistance =
                    Mathf.Max(point.DistanceTo(shadowCentre) - NameplateStyle.LevelCircleRadius, 0f);
                var shadowFade = 1f - Mathf.Clamp(shadowDistance / ShadowSize, 0f, 1f);
                var color = new Color(colors.Shadow, colors.Shadow.A * shadowFade * shadowFade);

                color = Blend(color, colors.Halo, MeasureCoverage(x, y, scale, IsInCircle(centre, HaloRadius)));
                color = Blend(color, colors.Ring,
                    MeasureCoverage(x, y, scale, IsInCircle(centre, NameplateStyle.LevelCircleRadius)));
                color = Blend(color, colors.Disc, MeasureCoverage(x, y, scale, IsInCircle(centre, DiscRadius)));

                image.SetPixel((int)region.Position.X + x, (int)region.Position.Y + y, color);
            }
        }
    }

    private static float MeasureCoverage(int x, int y, float scale, Func<Vector2, bool> isInside)
    {
        var inside = 0;

        for (var sampleY = 0; sampleY < Samples; sampleY++)
        {
            for (var sampleX = 0; sampleX < Samples; sampleX++)
            {
                var point = new Vector2(x + ((sampleX + 0.5f) / Samples), y + ((sampleY + 0.5f) / Samples)) / scale;

                if (isInside(point))
                {
                    inside++;
                }
            }
        }

        return (float)inside / (Samples * Samples);
    }

    private static bool IsInCapsule(Vector2 point, Vector2 size)
    {
        var radius = size.Y / 2f;
        var nearest = new Vector2(Mathf.Clamp(point.X, radius, size.X - radius), radius);

        return point.DistanceTo(nearest) <= radius;
    }

    private static Func<Vector2, bool> IsInCircle(Vector2 centre, float radius)
    {
        return point => point.DistanceTo(centre) <= radius;
    }

    private static Color Blend(Color under, Color over, float coverage)
    {
        var alpha = over.A * coverage;
        var outAlpha = alpha + (under.A * (1f - alpha));

        if (outAlpha <= 0f)
        {
            return Colors.Transparent;
        }

        var rgb = ((ToVector(over) * alpha) + (ToVector(under) * under.A * (1f - alpha))) / outAlpha;

        return new Color(rgb.X, rgb.Y, rgb.Z, outAlpha);
    }

    private static Vector3 ToVector(Color color)
    {
        return new Vector3(color.R, color.G, color.B);
    }

    public record LevelCircleColors(Color Shadow, Color Halo, Color Ring, Color Disc);

    private record DigitGlyph(Image Page, Rect2 Source, Vector2 Offset, float Advance);

    public record AtlasCapsule(Rect2 Region, int Margin, bool IsRing)
    {
        public Rect2 PaddedRegion => Region.Grow(Padding);

        public int PaddedMargin => Margin + Padding;

        public static Rect2 Pad(Rect2 rect)
        {
            return rect.Grow(Padding);
        }

        public static Rect2 PadLeft(Rect2 rect)
        {
            return rect.GrowIndividual(Padding, Padding, 0f, Padding);
        }

        public static AtlasCapsule Filled(AtlasCapsule previous, int height)
        {
            return Filled((int)previous.Region.End.X + Padding + Gap, height);
        }

        public static AtlasCapsule Filled(int x, int height)
        {
            return new AtlasCapsule(new Rect2(x + Padding, Padding, height + 2, height), (height + 1) / 2, false);
        }

        public static AtlasCapsule Ring(AtlasCapsule previous, int innerHeight)
        {
            var height = innerHeight + 2;

            return new AtlasCapsule(new Rect2(previous.Region.End.X + (2 * Padding) + Gap, Padding, height + 2, height),
                (height + 1) / 2, true);
        }
    }
}
