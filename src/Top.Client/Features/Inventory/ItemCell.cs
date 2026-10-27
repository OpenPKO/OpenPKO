using System.Globalization;
using Godot;
using Top.Client.Rendering.Textures;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Inventory;

public partial class ItemCell : Panel
{
    private const float DragPreviewAlpha = 0.85f;

    private static readonly Vector2 OverlayLineAcross = new Vector2(1f, 1f).Normalized();

    private static readonly Vector2 OverlayLineAlong = new Vector2(1f, -1f).Normalized();

    private TextureCache _textureCache = null!;

    private string? _iconPath;

    private bool _isDisabled;

    private bool _isBlocked;

    private bool _isLocked;

    private float _cooldownLeft;

    private bool _isDragged;

    private bool _isFaded;

    private int? _markRarity;

    private Color? _markGemColor;

    private Color? _markColor;

    private StyleBox? _markBorder;

    private StyleBox? _markGlow;

    [Export] public TextureRect SlotIcon { get; set; } = null!;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public Control CooldownFill { get; set; } = null!;

    [Export] public Label Count { get; set; } = null!;

    [Export] public Control DropRing { get; set; } = null!;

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

    public void ShowSlotIcon(Texture2D? slotIcon)
    {
        SlotIcon.Texture = slotIcon;
    }

    public void ShowItem(ItemEntry? item, int count, bool isDisabled)
    {
        Count.Text = count > 1 ? count.ToString(CultureInfo.InvariantCulture) : string.Empty;
        SlotIcon.Visible = item == null;

        UpdateIcon(item?.IconPath, isDisabled && item != null);
    }

    public Control BuildDragPreview()
    {
        var preview = new Control();
        var icon = new TextureRect
        {
            Texture = Icon.Texture,
            Size = Icon.Size,
            Position = -Icon.Size / 2f,
            ExpandMode = Icon.ExpandMode,
            StretchMode = Icon.StretchMode,
            TextureFilter = Icon.TextureFilter,
            Modulate = new Color(Colors.White, DragPreviewAlpha),
        };

        preview.AddChild(icon);

        return preview;
    }

    public void ShowMark(int? rarity, Color? gemColor)
    {
        _markRarity = rarity;
        _markGemColor = gemColor;

        UpdateMark();
    }

    public void ShowDragged(bool isDragged)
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

    public void ShowFaded(bool isFaded)
    {
        _isFaded = isFaded;

        Modulate = isFaded ? GetThemeColor(ItemCellStyle.FadedTintName) : Colors.White;
    }

    public void ShowCooldown(float cooldownLeft)
    {
        if (cooldownLeft == _cooldownLeft)
        {
            return;
        }

        var inset = -CooldownFill.OffsetBottom;

        _cooldownLeft = cooldownLeft;
        CooldownFill.Visible = cooldownLeft > 0f;
        CooldownFill.OffsetTop = -inset - ((Size.Y - (2f * inset)) * cooldownLeft);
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
        var reach = (Size.X + Size.Y) / Mathf.Sqrt2;
        var start = Size / 2f - OverlayLineAcross * (reach / 2f);

        for (var offset = width / 2f; offset < reach; offset += period)
        {
            var centre = start + OverlayLineAcross * offset;

            DrawLine(centre - OverlayLineAlong * reach, centre + OverlayLineAlong * reach, color, width, true);
        }
    }

    private void ApplyThemeColors()
    {
        SlotIcon.SelfModulate = GetThemeColor(ItemCellStyle.SlotIconColorName);
        Icon.SelfModulate = _isDisabled ? GetThemeColor(ItemCellStyle.IconDisabledColorName) : Colors.White;

        ShowDragged(_isDragged);
        ShowFaded(_isFaded);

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

    private static Texture2D ToGreyscale(Texture2D texture)
    {
        var image = texture.GetImage();

        if (image.IsCompressed())
        {
            image.Decompress();
        }

        image.Convert(Image.Format.La8);
        image.Convert(Image.Format.Rgba8);

        return ImageTexture.CreateFromImage(image);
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
            Icon.Texture = isDisabled && texture != null ? ToGreyscale(texture) : texture;
        }
    }

    private void UpdateCursor()
    {
        MouseDefaultCursorShape = _isBlocked || _isLocked ? CursorShape.Forbidden : CursorShape.Arrow;
    }
}
