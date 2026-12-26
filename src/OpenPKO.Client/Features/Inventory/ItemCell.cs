using System.Globalization;
using Godot;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Inventory;

public partial class ItemCell : Panel
{
    private static readonly Vector2 OverlayLineAcross = new Vector2(1f, 1f).Normalized();

    private static readonly Vector2 OverlayLineAlong = new Vector2(1f, -1f).Normalized();

    private TextureCache _textureCache = null!;

    private string? _iconPath;

    private bool _isDisabled;

    private bool _isBlocked;

    private bool _isLocked;

    private bool _isDragged;

    private bool _isFaded;

    private int? _markRarity;

    private Color? _markGemColor;

    private Color? _markColor;

    private StyleBox? _markBorder;

    private StyleBox? _markGlow;

    [Export] public TextureRect SlotIcon { get; set; } = null!;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public CooldownFill CooldownFill { get; set; } = null!;

    [Export] public Label Count { get; set; } = null!;

    [Export] public Control DropRing { get; set; } = null!;

    [Export] public ToggleFrame ToggleFrame { get; set; } = null!;

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && SlotIcon is not null)
        {
            ApplyThemeColors();
        }
    }

    public void Setup(TextureCache textureCache)
    {
        _textureCache = textureCache;
    }

    public void SetSlotIcon(Texture2D? slotIcon)
    {
        SlotIcon.Texture = slotIcon;
    }

    public void ShowItem(ItemEntry? item, int count, bool isDisabled)
    {
        Count.Text = count > 1 ? count.ToString(CultureInfo.InvariantCulture) : string.Empty;
        SlotIcon.Visible = item == null;

        UpdateIcon(item?.IconPath, isDisabled && item != null);
    }

    public void SetMark(int? rarity, Color? gemColor)
    {
        _markRarity = rarity;
        _markGemColor = gemColor;

        UpdateMark();
    }

    public void SetDragged(bool isDragged)
    {
        _isDragged = isDragged;

        var color = isDragged ? GetThemeColor(ItemCellStyle.FadedTintName) : Colors.White;

        Icon.Modulate = color;
        Count.Modulate = color;
    }

    public void ShowDropRing(bool isShown)
    {
        DropRing.Visible = isShown;

        if (isShown)
        {
            DropRing.GlobalPosition = GlobalPosition;
            DropRing.Size = Size;
        }
    }

    public void SetFaded(bool isFaded)
    {
        _isFaded = isFaded;

        Modulate = isFaded ? GetThemeColor(ItemCellStyle.FadedTintName) : Colors.White;
    }

    public void ShowCooldown(float cooldownLeft)
    {
        CooldownFill.SetCooldown(cooldownLeft);
    }

    public void SetBlocked(bool isBlocked)
    {
        if (isBlocked == _isBlocked)
        {
            return;
        }

        _isBlocked = isBlocked;

        UpdateCursor();

        QueueRedraw();
    }

    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;

        UpdateCursor();
    }

    public override void _Draw()
    {
        if (_isBlocked)
        {
            DrawBlockedOverlay();
        }

        if (_markGlow != null && _markBorder != null)
        {
            var rect = new Rect2(Vector2.Zero, Size);

            DrawStyleBox(_markGlow, rect);
            DrawStyleBox(_markBorder, rect);
        }
    }

    private void DrawBlockedOverlay()
    {
        var color = GetThemeColor(ItemCellStyle.BlockedOverlayColorName);
        var width = GetThemeConstant(ItemCellStyle.BlockedOverlayLineWidthName);
        var period = GetThemeConstant(ItemCellStyle.BlockedOverlayLinePeriodName);

        if (period <= 0)
        {
            return;
        }

        var lineLength = (Size.X + Size.Y) / Mathf.Sqrt2;
        var start = Size / 2f - OverlayLineAcross * (lineLength / 2f);
        var along = OverlayLineAlong * lineLength;
        var halfWidth = OverlayLineAcross * (width / 2f);
        Vector2[] cellShape = [Vector2.Zero, new Vector2(Size.X, 0f), Size, new Vector2(0f, Size.Y)];

        for (var offset = width / 2f; offset < lineLength; offset += period)
        {
            var centre = start + OverlayLineAcross * offset;

            Vector2[] line =
            [
                centre - along - halfWidth, centre + along - halfWidth,
                centre + along + halfWidth, centre - along + halfWidth
            ];

            foreach (var shape in Geometry2D.IntersectPolygons(line, cellShape))
            {
                DrawColoredPolygon(shape, color);
            }
        }
    }

    private void ApplyThemeColors()
    {
        SlotIcon.SelfModulate = GetThemeColor(ItemCellStyle.SlotIconColorName);
        Icon.SelfModulate = _isDisabled ? GetThemeColor(ItemCellStyle.IconDisabledColorName) : Colors.White;

        SetDragged(_isDragged);
        SetFaded(_isFaded);

        _markColor = null;
        UpdateMark();
    }

    private void UpdateMark()
    {
        var color = MarkColorOf(_markRarity, _markGemColor);

        if (color == _markColor)
        {
            return;
        }

        _markColor = color;
        _markBorder = color is { } border ? TintStyle(ItemCellStyle.MarkBorderName, border) : null;
        _markGlow = color is { } glow ? TintStyle(ItemCellStyle.MarkGlowName, glow) : null;

        QueueRedraw();
    }

    private Color? MarkColorOf(int? rarity, Color? gemColor)
    {
        if (gemColor != null)
        {
            return gemColor;
        }

        return ItemCellStyle.MarkColorNames.TryGetValue(ItemRarityColors.KeyOf(rarity), out var name)
            ? GetThemeColor(name)
            : null;
    }

    private StyleBoxFlat TintStyle(StringName name, Color color)
    {
        var style = (StyleBoxFlat)GetThemeStylebox(name).Duplicate();

        style.BorderColor *= color;
        style.BgColor *= color;

        return style;
    }

    private async void UpdateIcon(string? iconPath, bool isDisabled)
    {
        if (iconPath == _iconPath && isDisabled == _isDisabled)
        {
            return;
        }

        _iconPath = iconPath;
        _isDisabled = isDisabled;
        Icon.SelfModulate = isDisabled ? GetThemeColor(ItemCellStyle.IconDisabledColorName) : Colors.White;

        if (iconPath == null)
        {
            Icon.Texture = null;

            return;
        }

        var texture = await _textureCache.Read(iconPath);

        if (iconPath == _iconPath && isDisabled == _isDisabled && IsInstanceValid(this))
        {
            Icon.Texture = isDisabled && texture != null ? GreyscaleTexture.Create(texture) : texture;
        }
    }

    private void UpdateCursor()
    {
        MouseDefaultCursorShape = _isBlocked || _isLocked ? CursorShape.Forbidden : CursorShape.Arrow;
    }
}
