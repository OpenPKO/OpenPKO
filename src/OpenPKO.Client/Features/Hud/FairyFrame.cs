using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Hud;

public partial class FairyFrame : Control
{
    private const double BlinkSeconds = 0.55;

    private const float DimmedOverlayOpacity = 0.35f;

    private double _blinkElapsed;

    private bool _isBlinkLit;

    private bool _isFullGrowth;

    private ItemTable _itemTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private Localizer _localizer = null!;

    private Fairy? _fairy;

    private CharacterState? _player;

    private CharacterInventory? _inventory;

    private bool _isHovered;

    private string? _iconPath;

    [Export] public TextureRect Icon { get; set; } = null!;

    [Export] public Control FullGrowthBackground { get; set; } = null!;

    [Export] public HudBar StaminaBar { get; set; } = null!;

    [Export] public FairyGrowthBar GrowthBar { get; set; } = null!;

    [Export] public Label LevelLabel { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public Timer TooltipRefreshTimer { get; set; } = null!;

    public override void _Ready()
    {
        MouseEntered += () => SetHovered(true);
        MouseExited += () => SetHovered(false);
        VisibilityChanged += ShowTooltip;
        TooltipRefreshTimer.Timeout += ShowTooltip;

        SetProcess(false);
    }

    public override void _Notification(int what)
    {
        if (what is (int)NotificationDragBegin or (int)NotificationDragEnd)
        {
            ShowTooltip();
        }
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

        SetBlink();
    }

    public void Setup(ItemTable itemTable, ItemTooltipMapper itemTooltipMapper, TextureCache textureCache,
        Localizer localizer)
    {
        _itemTable = itemTable;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textureCache;
        _localizer = localizer;

        _localizer.Bind(LevelLabel, Label.PropertyName.Text, "hud.level", ReadLevelArguments);

        Tooltip.Setup(localizer);
        localizer.LanguageChanged += ShowTooltip;
        TreeExiting += () => localizer.LanguageChanged -= ShowTooltip;
    }

    public void SetInventory(CharacterInventory inventory)
    {
        _inventory = inventory;

        ShowTooltip();
    }

    public void ShowPlayer(CharacterState player)
    {
        var fairy = player.Look?.Fairy;

        _player = player;
        Visible = fairy != null;

        if (fairy == null)
        {
            SetFullGrowth(false);

            return;
        }

        _fairy = fairy;

        _localizer.Refresh(LevelLabel);

        UpdateIcon(FindItem(fairy.AppearanceItemId ?? fairy.ItemId)?.IconPath);

        StaminaBar.UpdateAmount(fairy.Stamina, fairy.MaxStamina);
        GrowthBar.UpdateAmount(fairy.Growth, fairy.MaxGrowth);

        SetFullGrowth(fairy.MaxGrowth > 0 && fairy.Growth >= fairy.MaxGrowth);
        ShowTooltip();
    }

    private Dictionary<string, object> ReadLevelArguments()
    {
        return new Dictionary<string, object>
        {
            ["level"] = _fairy?.Level ?? 0
        };
    }

    private void SetHovered(bool isHovered)
    {
        _isHovered = isHovered;

        ShowTooltip();
    }

    private void ShowTooltip()
    {
        if (!_isHovered || !IsVisibleInTree() || GetViewport().GuiIsDragging() || _player == null
            || _inventory?.Equipment[(int)EquipmentSlot.Fairy] is not { } instance
            || FindItem(instance.ItemId) is not { } item)
        {
            TooltipRefreshTimer.Stop();
            Tooltip.Hide();

            return;
        }

        var description = _itemTooltipMapper.Map(item, instance, ItemPlace.Equipment, _player, DateTimeOffset.UtcNow);

        Tooltip.ShowItem(description with { TypeLine = null, Text = null, TradeValue = null }, [], GetGlobalRect());

        if (description.Expiry == null)
        {
            TooltipRefreshTimer.Stop();
        }
        else if (TooltipRefreshTimer.IsStopped())
        {
            TooltipRefreshTimer.Start();
        }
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

        FullGrowthBackground.Visible = isFull;

        SetProcess(isFull);
        SetBlink();
    }

    private void SetBlink()
    {
        GrowthBar.IsFull = _isBlinkLit;
        FullGrowthBackground.Modulate = new Color(1f, 1f, 1f, _isBlinkLit ? 1f : DimmedOverlayOpacity);
    }
}
