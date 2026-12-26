using System;
using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.SkillStates;

public partial class StateIconRow : HFlowContainer
{
    private const float TooltipGap = 6f;

    private readonly List<StateIcon> _icons = [];

    private TextureCache _textureCache = null!;

    private Localizer? _localizer;

    private StateIcon? _hovered;

    [Export] public PackedScene IconScene { get; set; } = null!;

    [Export] public Tooltip? Tooltip { get; set; }

    [Export] public bool PassesClicksToParent { get; set; }

    public IReadOnlyList<StateIcon> Icons => _icons;

    public override void _Ready()
    {
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        var now = DateTime.UtcNow;

        foreach (var icon in _icons)
        {
            icon.UpdateTime(now);
        }

        UpdateTooltip(now);
    }

    public void Setup(TextureCache textureCache, Localizer? localizer = null)
    {
        _textureCache = textureCache;
        _localizer = localizer;
    }

    public void SetStates(IReadOnlyList<SkillState> states)
    {
        var now = DateTime.UtcNow;

        while (_icons.Count < states.Count)
        {
            AddIcon();
        }

        while (_icons.Count > states.Count)
        {
            RemoveIcon(_icons[^1]);
        }

        for (var index = 0; index < states.Count; index++)
        {
            _icons[index].SetState(states[index], now);
        }

        SetProcess(_icons.Count > 0);
        UpdateTooltip(now);
    }

    private void AddIcon()
    {
        var icon = IconScene.Instantiate<StateIcon>();

        if (PassesClicksToParent)
        {
            icon.MouseFilter = MouseFilterEnum.Pass;
        }

        icon.Setup(_textureCache, _localizer);
        icon.MouseEntered += () => HoverIcon(icon);
        icon.MouseExited += () => HoverIcon(null);

        AddChild(icon);
        _icons.Add(icon);
    }

    private void RemoveIcon(StateIcon icon)
    {
        if (icon == _hovered)
        {
            HoverIcon(null);
        }

        _icons.Remove(icon);
        RemoveChild(icon);
        icon.QueueFree();
    }

    private void HoverIcon(StateIcon? icon)
    {
        _hovered = icon;

        if (icon == null)
        {
            Tooltip?.Hide();
        }

        UpdateTooltip(DateTime.UtcNow);
    }

    private void UpdateTooltip(DateTime now)
    {
        if (Tooltip == null || _localizer == null || _hovered is not { } icon)
        {
            return;
        }

        if (!icon.Visible)
        {
            Tooltip.Hide();

            return;
        }

        var state = icon.State;

        Tooltip.SetTexts(state.Entry.Name,
            _localizer.Text(StateTime.SelectTooltipText(state.Level, state.MeasureTimeLeft(now))));
        Tooltip.MoveUnder(icon.GetGlobalRect(), TooltipGap);
        Tooltip.Show();
    }
}
