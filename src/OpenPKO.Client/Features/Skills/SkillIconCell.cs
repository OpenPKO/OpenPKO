using Godot;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;

namespace OpenPKO.Client.Features.Skills;

public partial class SkillIconCell : Panel
{
    private TextureCache _textureCache = null!;

    private string? _iconPath;

    private bool _isDisabled;

    private bool _isDragged;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public CooldownFill CooldownFill { get; set; } = null!;

    [Export] public ToggleFrame ToggleFrame { get; set; } = null!;

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && Icon is not null)
        {
            UpdateIconTint();
        }
    }

    public void Setup(TextureCache textureCache)
    {
        _textureCache = textureCache;
    }

    public async void SetIcon(string iconPath, bool isDisabled)
    {
        if (iconPath == _iconPath && isDisabled == _isDisabled)
        {
            return;
        }

        _iconPath = iconPath;
        _isDisabled = isDisabled;
        UpdateIconTint();

        var texture = await _textureCache.Read(iconPath);

        if (iconPath == _iconPath && isDisabled == _isDisabled && IsInstanceValid(this))
        {
            Icon.Texture = isDisabled && texture != null ? GreyscaleTexture.Create(texture) : texture;
        }
    }

    public void SetDragged(bool isDragged)
    {
        _isDragged = isDragged;
        UpdateIconTint();
    }

    public void SetCooldown(float cooldownLeft)
    {
        CooldownFill.SetCooldown(cooldownLeft);
    }

    private void UpdateIconTint()
    {
        Icon.SelfModulate = _isDisabled ? GetThemeColor(SkillIconCellStyle.IconDisabledColorName) : Colors.White;
        Icon.Modulate = _isDragged ? GetThemeColor(SkillIconCellStyle.FadedTintName) : Colors.White;
    }
}
