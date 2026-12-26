using System.Collections.Generic;
using System.Linq;
using Godot;

namespace OpenPKO.Client.Features.Maps.Views;

public partial class MapAreaLabelLayer : Control
{
    private readonly List<MapAreaLabel> _labels = [];

    private Vector2 _offset;

    public Vector2 Offset
    {
        get => _offset;
        set
        {
            if (_offset != value)
            {
                _offset = value;
                QueueRedraw();
            }
        }
    }

    public void SetLabels(IReadOnlyList<MapAreaLabel> labels)
    {
        if (_labels.SequenceEqual(labels))
        {
            return;
        }

        _labels.Clear();
        _labels.AddRange(labels);

        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(_offset);

        var font = GetThemeFont(MapWindowStyle.FontName, MapWindowStyle.AreaLabels);
        var outlineSize = GetThemeConstant(MapWindowStyle.OutlineSizeName, MapWindowStyle.AreaLabels);
        var outline = GetThemeColor(MapWindowStyle.OutlineColorName, MapWindowStyle.AreaLabels);

        foreach (var label in _labels)
        {
            var fontSize = GetThemeFontSize(
                label.IsCity ? MapWindowStyle.CityFontSizeName : MapWindowStyle.FontSizeName,
                MapWindowStyle.AreaLabels);
            var color = GetThemeColor(label.IsCity ? MapWindowStyle.CityColorName : MapWindowStyle.ColorName,
                MapWindowStyle.AreaLabels);
            var text = label.Name.ToUpperInvariant();
            var width = font.GetStringSize(text, HorizontalAlignment.Left, -1f, fontSize).X;
            var baseline = label.Position
                           + new Vector2(-width / 2f, (font.GetAscent(fontSize) - font.GetDescent(fontSize)) / 2f);

            DrawStringOutline(font, baseline, text, HorizontalAlignment.Left, -1f, fontSize, outlineSize, outline);
            DrawString(font, baseline, text, HorizontalAlignment.Left, -1f, fontSize, color);
        }
    }
}
