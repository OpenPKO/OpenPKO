using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Characters;

public partial class NameplateAtlasTexture : ImageTexture
{
    private const string LevelDigits = "0123456789";

    private const int DigitScalePerUiScale = 2;

    public Font LevelFont { get; init; } = null!;

    public int LevelFontSize { get; init; }

    public float DigitScale { get; private set; }

    public IReadOnlyList<LevelDigit> Digits { get; private set; } = [];

    public float Ascent { get; private set; }

    public float Descent { get; private set; }

    public void BakeDigits(float uiScale)
    {
        var fontSize = Mathf.Max(1, Mathf.RoundToInt(LevelFontSize * DigitScalePerUiScale * uiScale));
        var digitScale = (float)fontSize / LevelFontSize;

        if (digitScale == DigitScale)
        {
            return;
        }

        var glyphs = ShapeDigits(fontSize);
        var digitArea = Vector2I.Zero;

        foreach (var glyph in glyphs)
        {
            digitArea = new Vector2I(digitArea.X + NameplateAtlas.Gap + (int)glyph.Source.Size.X,
                Mathf.Max(digitArea.Y, (int)glyph.Source.Size.Y));
        }

        var image = NameplateAtlas.PaintBoxes(digitArea);

        DigitScale = digitScale;
        Digits = CopyDigits(image, glyphs);
        Ascent = LevelFont.GetAscent(fontSize);
        Descent = LevelFont.GetDescent(fontSize);

        SetImage(image);
    }

    private List<DigitGlyph> ShapeDigits(int fontSize)
    {
        var textServer = TextServerManager.GetPrimaryInterface();
        var line = new TextLine();
        var glyphs = new List<DigitGlyph>(LevelDigits.Length);

        line.AddString(LevelDigits, LevelFont, fontSize);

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

    private static LevelDigit[] CopyDigits(Image image, List<DigitGlyph> glyphs)
    {
        var digits = new LevelDigit[glyphs.Count];
        var x = NameplateAtlas.DigitStart;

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

            digits[digit] = new LevelDigit(new Rect2(x, 0f, source.Size), glyph.Offset, glyph.Advance);
            x += (int)source.Size.X + NameplateAtlas.Gap;
        }

        return digits;
    }

    public record LevelDigit(Rect2 Region, Vector2 Offset, float Advance);

    private record DigitGlyph(Image Page, Rect2 Source, Vector2 Offset, float Advance);
}
