using System;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Craft;

public partial class CraftSlot : VBoxContainer
{
    private const string ResourcePrefix = "res://";

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName LineSpacingName = "line_spacing";

    private static readonly StringName NormalName = "normal";

    private int _captionLineCount = 1;

    private TextureCache _textureCache = null!;

    private string? _glyphPath;

    [Export] public ItemCell Cell { get; set; } = null!;

    [Export] public Label Caption { get; set; } = null!;

    public override void _Ready()
    {
        Caption.ThemeChanged += ReserveCaptionLines;
    }

    public void Setup(TextureCache textureCache)
    {
        _textureCache = textureCache;
        Cell.Setup(textureCache);
    }

    public void SetCaptionLineCount(int lineCount)
    {
        _captionLineCount = lineCount;
        Caption.MaxLinesVisible = lineCount;
        Caption.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        ReserveCaptionLines();
    }

    public void FillItem(ItemEntry? item, int count, int? rarity, string? glyphPath)
    {
        Cell.ShowItem(item, count, false);
        Cell.SetMark(item != null ? rarity : null, null);

        LoadGlyph(glyphPath);
    }

    public void FillCounter(CraftMaterialCount? count, bool hasItem)
    {
        Cell.Count.Text = count is { } shown
            ? string.Create(CultureInfo.InvariantCulture, $"{shown.InBag}/{shown.Total}")
            : string.Empty;
        Cell.Count.ThemeTypeVariation = !hasItem ? CraftWindowStyle.EmptySlotCounter
            : count is { } counted && counted.InBag < counted.Total ? CraftWindowStyle.ShortSlotCounter
            : CraftWindowStyle.SlotCounter;
    }

    public void MarkDrop(CraftSlotCheck? check, bool isLocked)
    {
        Cell.ShowDropRing(check == CraftSlotCheck.Accepts);
        Cell.SetFaded(check is CraftSlotCheck.Rejects or CraftSlotCheck.NeedsBlueprint);
        Caption.ThemeTypeVariation = check switch
        {
            CraftSlotCheck.Accepts => CraftWindowStyle.PrimarySlotCaption,
            CraftSlotCheck.Rejects or CraftSlotCheck.NeedsBlueprint => CraftWindowStyle.DisabledSlotCaption,
            _ => isLocked ? CraftWindowStyle.DisabledSlotCaption : CraftWindowStyle.SlotCaption,
        };
    }

    private void ReserveCaptionLines()
    {
        var lineHeight = Caption.GetThemeFont(FontName).GetHeight(Caption.GetThemeFontSize(FontSizeName));
        var height = (lineHeight * _captionLineCount)
                     + (Caption.GetThemeConstant(LineSpacingName) * (_captionLineCount - 1))
                     + Caption.GetThemeStylebox(NormalName).GetMinimumSize().Y;

        Caption.CustomMinimumSize = new Vector2(Caption.CustomMinimumSize.X, Mathf.Ceil(height));
    }

    private async void LoadGlyph(string? glyphPath)
    {
        if (glyphPath == _glyphPath)
        {
            return;
        }

        _glyphPath = glyphPath;

        var glyph = glyphPath == null ? null
            : glyphPath.StartsWith(ResourcePrefix, StringComparison.Ordinal) ? GD.Load<Texture2D>(glyphPath)
            : await _textureCache.Read(glyphPath);

        if (glyphPath == _glyphPath && IsInstanceValid(this))
        {
            Cell.SetSlotIcon(glyph);
        }
    }
}
