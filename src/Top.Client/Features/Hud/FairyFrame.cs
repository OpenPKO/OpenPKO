using System.Collections.Generic;
using Godot;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Hud;

public partial class FairyFrame : Control
{
    private const double BlinkSeconds = 0.55;

    private const float DimmedOverlayOpacity = 0.35f;

    private double _blinkElapsed;

    private bool _isBlinkLit;

    private bool _isFullGrowth;

    private ItemTable _itemTable = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private Fairy? _fairy;

    private string? _iconPath;

    [Export] public FairyOrbGlow OrbGlow { get; set; } = null!;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public Control FullGrowthBackground { get; set; } = null!;

    [Export] public HudBar StaminaBar { get; set; } = null!;

    [Export] public FairyGrowthBar GrowthBar { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public Control Tip { get; set; } = null!;

    [Export] public Label TipHeader { get; set; } = null!;

    public override void _Ready()
    {
        Tip.Hide();

        MouseEntered += Tip.Show;
        MouseExited += Tip.Hide;

        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        _blinkElapsed += delta;

        if (_blinkElapsed < BlinkSeconds)
        {
            return;
        }

        _blinkElapsed -= BlinkSeconds;
        _isBlinkLit = !_isBlinkLit;

        ShowBlink();
    }

    public void Setup(ItemTable itemTable, TextureCache textureCache, Localizer localizer)
    {
        _itemTable = itemTable;
        _textureCache = textureCache;
        _localizer = localizer;

        _localizer.Bind(LevelLabel, Label.PropertyName.Text, "hud.level", ReadLevelArguments);
    }

    public void ShowFairy(Fairy? fairy)
    {
        Visible = fairy != null;

        if (fairy == null)
        {
            Tip.Hide();
            SetFullGrowth(false);

            return;
        }

        _fairy = fairy;

        _localizer.Refresh(LevelLabel);
        _localizer.Bind(TipHeader, Label.PropertyName.Text,
            FindItem(fairy.ItemId)?.Name is { Length: > 0 } ? "hud.fairy.tip-header" : "hud.level", ReadLevelArguments);

        UpdateIcon(FindItem(fairy.AppearanceItemId ?? fairy.ItemId)?.IconPath);

        StaminaBar.UpdateAmount(fairy.Stamina, fairy.MaxStamina);
        GrowthBar.UpdateAmount(fairy.Growth, fairy.MaxGrowth);

        SetFullGrowth(fairy.MaxGrowth > 0 && fairy.Growth >= fairy.MaxGrowth);
    }

    private Dictionary<string, object> ReadLevelArguments()
    {
        return new Dictionary<string, object>
        {
            ["level"] = _fairy?.Level ?? 0,
            ["name"] = _fairy != null ? FindItem(_fairy.ItemId)?.Name ?? "" : ""
        };
    }

    private ItemEntry? FindItem(int itemId)
    {
        return _itemTable.TryGetById(itemId, out var item) ? item : null;
    }

    private async void UpdateIcon(string? iconPath)
    {
        if (iconPath == _iconPath)
        {
            return;
        }

        _iconPath = iconPath;

        if (iconPath == null)
        {
            SetTexture(null);

            return;
        }

        var texture = await _textureCache.Read(iconPath);

        if (iconPath == _iconPath && IsInstanceValid(this))
        {
            SetTexture(texture);
        }
    }

    private void SetTexture(Texture2D? texture)
    {
        Icon.Texture = texture;
        Icon.Visible = texture != null;
    }

    private void SetFullGrowth(bool isFull)
    {
        if (isFull == _isFullGrowth)
        {
            return;
        }

        _isFullGrowth = isFull;
        _isBlinkLit = false;
        _blinkElapsed = 0.0;

        OrbGlow.IsFull = isFull;
        FullGrowthBackground.Visible = isFull;

        SetProcess(isFull);
        ShowBlink();
    }

    private void ShowBlink()
    {
        GrowthBar.IsFull = _isBlinkLit;
        FullGrowthBackground.Modulate = new Color(1f, 1f, 1f, _isBlinkLit ? 1f : DimmedOverlayOpacity);
    }
}
