using System.Globalization;
using Godot;
using Top.Client.Rendering.Textures;
using Top.Client.UI;

namespace Top.Client.Features.Hotbars;

public partial class HotbarSlotCell : Panel
{
    private const float ItemIconInset = 6f;

    private TextureCache _textureCache = null!;

    private string? _iconPath;

    private Texture2D? _texture;

    private Texture2D? _greyTexture;

    private bool _isDisabled;

    private bool _isLowMana;

    private bool _isArmed;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public Label KeyLabel { get; set; } = null!;

    [Export] public Panel Border { get; set; } = null!;

    [Export] public CooldownFill CooldownFill { get; set; } = null!;

    [Export] public Label Count { get; set; } = null!;

    [Export] public ToggleFrame ToggleFrame { get; set; } = null!;

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && Icon is not null)
        {
            UpdateArt();
        }
    }

    public void Setup(TextureCache textureCache, string key)
    {
        _textureCache = textureCache;
        KeyLabel.Text = key;
    }

    public void SetCount(int count)
    {
        Count.Text = count > 1 ? count.ToString(CultureInfo.InvariantCulture) : string.Empty;
    }

    public async void SetIcon(string? iconPath, bool isItem = false)
    {
        var inset = isItem ? ItemIconInset : 0f;

        Icon.OffsetLeft = inset;
        Icon.OffsetTop = inset;
        Icon.OffsetRight = -inset;
        Icon.OffsetBottom = -inset;

        if (iconPath == _iconPath)
        {
            return;
        }

        _iconPath = iconPath;
        _texture = null;
        _greyTexture = null;

        if (iconPath == null)
        {
            UpdateArt();

            return;
        }

        var texture = await _textureCache.Read(iconPath);

        if (iconPath == _iconPath && IsInstanceValid(this))
        {
            _texture = texture;
            UpdateArt();
        }
    }

    public void SetDisabled(bool isDisabled)
    {
        if (isDisabled != _isDisabled)
        {
            _isDisabled = isDisabled;
            UpdateArt();
        }
    }

    public void SetLowMana(bool isLowMana)
    {
        if (isLowMana != _isLowMana)
        {
            _isLowMana = isLowMana;
            UpdateArt();
        }
    }

    public void SetArmed(bool isArmed)
    {
        if (isArmed == _isArmed)
        {
            return;
        }

        _isArmed = isArmed;
        Border.ThemeTypeVariation = isArmed ? HotbarSlotCellStyle.ArmedBorder : HotbarSlotCellStyle.Border;
        UpdateArt();
    }

    public void SetCooldown(float cooldownLeft)
    {
        CooldownFill.SetCooldown(cooldownLeft);
    }

    private void UpdateArt()
    {
        if (_isDisabled && _texture != null)
        {
            _greyTexture ??= GreyscaleTexture.Create(_texture);
        }

        Icon.Texture = _isDisabled ? _greyTexture : _texture;
        Icon.SelfModulate = IconTint();
    }

    private Color IconTint()
    {
        var tint = _isDisabled ? GetThemeColor(HotbarSlotCellStyle.IconDisabledColorName)
            : _isLowMana ? GetThemeColor(HotbarSlotCellStyle.IconLowManaColorName)
            : Colors.White;

        return _isArmed ? tint * GetThemeColor(HotbarSlotCellStyle.IconArmedColorName) : tint;
    }
}
