using System;
using Godot;

namespace OpenPKO.Client.Features.Hud;

public partial class ZoneBannerTitle : Control
{
    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName FontColorName = "font_color";

    private static readonly StringName ShadowColorName = "font_shadow_color";

    private static readonly StringName ShadowOffsetXName = "shadow_offset_x";

    private static readonly StringName ShadowOffsetYName = "shadow_offset_y";

    private static readonly StringName ShadowOutlineSizeName = "shadow_outline_size";

    private readonly TextLine _line = new();

    private Glyph[] _glyphs = [];

    private int _letterCount;

    private string _text = "";

    private float _addedLetterSpacing;

    [Export]
    public string Text
    {
        get => _text;
        set
        {
            _text = value;
            ShapeLine();
        }
    }

    [Export]
    public float AddedLetterSpacing
    {
        get => _addedLetterSpacing;
        set
        {
            _addedLetterSpacing = value;
            UpdateMinimumSize();
            QueueRedraw();
        }
    }

    public int FontSize => GetThemeFontSize(FontSizeName, ZoneBannerStyle.Title);

    private float AddedWidth => _addedLetterSpacing * Math.Max(_letterCount - 1, 0);

    public override Vector2 _GetMinimumSize()
    {
        return _line.GetSize() + new Vector2(AddedWidth, 0f);
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            ShapeLine();
        }
    }

    public override void _Draw()
    {
        var textServer = TextServerManager.GetPrimaryInterface();
        var canvas = GetCanvasItem();
        var lineSize = _line.GetSize();
        var origin = new Vector2((Size.X - lineSize.X - AddedWidth) / 2f,
            ((Size.Y - lineSize.Y) / 2f) + _line.GetLineAscent());
        var shadowColor = GetThemeColor(ShadowColorName, ZoneBannerStyle.Title);
        var shadowOffset = new Vector2(GetThemeConstant(ShadowOffsetXName, ZoneBannerStyle.Title),
            GetThemeConstant(ShadowOffsetYName, ZoneBannerStyle.Title));
        var shadowOutlineSize = GetThemeConstant(ShadowOutlineSizeName, ZoneBannerStyle.Title);
        var fontColor = GetThemeColor(FontColorName, ZoneBannerStyle.Title);

        if (shadowColor.A > 0f)
        {
            foreach (var glyph in _glyphs)
            {
                var position = origin + ToOffset(glyph) + shadowOffset;

                textServer.FontDrawGlyph(glyph.FontRid, canvas, glyph.FontSize, position, glyph.Index, shadowColor);

                if (shadowOutlineSize > 0)
                {
                    textServer.FontDrawGlyphOutline(glyph.FontRid, canvas, glyph.FontSize, shadowOutlineSize, position,
                        glyph.Index, shadowColor);
                }
            }
        }

        foreach (var glyph in _glyphs)
        {
            textServer.FontDrawGlyph(glyph.FontRid, canvas, glyph.FontSize, origin + ToOffset(glyph), glyph.Index,
                fontColor);
        }
    }

    private Vector2 ToOffset(Glyph glyph)
    {
        return glyph.Offset + new Vector2(glyph.Letter * _addedLetterSpacing, 0f);
    }

    private void ShapeLine()
    {
        var textServer = TextServerManager.GetPrimaryInterface();

        _line.Clear();
        _line.AddString(textServer.StringToUpper(_text), GetThemeFont(FontName, ZoneBannerStyle.Title), FontSize);

        var glyphs = textServer.ShapedTextGetGlyphs(_line.GetRid());
        var shaped = new Glyph[glyphs.Count];
        var advance = 0f;
        var letter = -1;
        var letterStart = -1;

        for (var i = 0; i < glyphs.Count; i++)
        {
            var glyph = glyphs[i];
            var start = glyph["start"].AsInt32();

            if (start != letterStart)
            {
                letter++;
                letterStart = start;
            }

            shaped[i] = new Glyph(glyph["font_rid"].AsRid(), glyph["font_size"].AsInt32(), glyph["index"].AsInt32(),
                new Vector2(advance, 0f) + glyph["offset"].AsVector2(), letter);
            advance += glyph["advance"].AsSingle();
        }

        _glyphs = shaped;
        _letterCount = letter + 1;

        UpdateMinimumSize();
        QueueRedraw();
    }

    private record Glyph(Rid FontRid, int FontSize, int Index, Vector2 Offset, int Letter);
}
