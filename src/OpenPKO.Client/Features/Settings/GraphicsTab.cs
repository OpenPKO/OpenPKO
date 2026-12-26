using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;

namespace OpenPKO.Client.Features.Settings;

public partial class GraphicsTab : SettingsTab
{
    private static readonly GraphicsPreset[] Presets = [GraphicsPreset.Low, GraphicsPreset.Medium, GraphicsPreset.High];

    private static readonly AntiAliasing[] AntiAliasings = Enum.GetValues<AntiAliasing>();

    private static readonly ShadowQuality[] ShadowQualities = Enum.GetValues<ShadowQuality>();

    private ClientSettings _settings = null!;

    private Localizer _localizer = null!;

    [Export] public Dropdown PresetDropdown { get; set; } = null!;

    [Export] public Dropdown AntiAliasingDropdown { get; set; } = null!;

    [Export] public Dropdown RenderScaleDropdown { get; set; } = null!;

    [Export] public Dropdown ShadowQualityDropdown { get; set; } = null!;

    public void Setup(ClientSettings settings, Localizer localizer)
    {
        _settings = settings;
        _localizer = localizer;
    }

    public override void _EnterTree()
    {
        _settings.AntiAliasingChanged += RefreshSettings;
        _settings.RenderScaleChanged += RefreshSettings;
        _settings.ShadowQualityChanged += RefreshSettings;
        _localizer.LanguageChanged += UpdateDropdowns;
    }

    public override void _ExitTree()
    {
        _settings.AntiAliasingChanged -= RefreshSettings;
        _settings.RenderScaleChanged -= RefreshSettings;
        _settings.ShadowQualityChanged -= RefreshSettings;
        _localizer.LanguageChanged -= UpdateDropdowns;
    }

    public override void _Ready()
    {
        PresetDropdown.ItemSelected += index => GraphicsSettings.ChangePreset(_settings, Presets[index]);
        AntiAliasingDropdown.ItemSelected += index => _settings.ChangeAntiAliasing(AntiAliasings[index]);
        RenderScaleDropdown.ItemSelected += index => _settings.ChangeRenderScale(ClientSettings.RenderScales[index]);
        ShadowQualityDropdown.ItemSelected += index => _settings.ChangeShadowQuality(ShadowQualities[index]);

        UpdateDropdowns();
    }

    public override void ResetToDefaults()
    {
        _settings.ResetAntiAliasing();
        _settings.ResetRenderScale();
        _settings.ResetShadowQuality();
    }

    private void UpdateDropdowns()
    {
        PresetDropdown.SetItems(Presets.Select(preset => _localizer.Text(GetTextKey(preset))).ToList());
        PresetDropdown.PlaceholderText = _localizer.Text(GetTextKey(GraphicsPreset.Custom));
        AntiAliasingDropdown.SetItems(AntiAliasings.Select(value => _localizer.Text(GetTextKey(value))).ToList());
        RenderScaleDropdown.SetItems(ClientSettings.RenderScales.Select(percent => _localizer.Text(
            "settings.render-scale.percent", new Dictionary<string, object> { ["percent"] = percent })).ToList());
        ShadowQualityDropdown.SetItems(ShadowQualities.Select(quality => _localizer.Text(GetTextKey(quality)))
            .ToList());

        RefreshSettings();
    }

    private void RefreshSettings()
    {
        PresetDropdown.Select(Array.IndexOf(Presets, GraphicsSettings.FindPreset(_settings)));
        AntiAliasingDropdown.Select(Array.IndexOf(AntiAliasings, _settings.AntiAliasing));
        RenderScaleDropdown.Select(ClientSettings.RenderScales.ToList().IndexOf(_settings.RenderScale));
        ShadowQualityDropdown.Select(Array.IndexOf(ShadowQualities, _settings.ShadowQuality));
    }

    private static string GetTextKey(GraphicsPreset preset)
    {
        return preset switch
        {
            GraphicsPreset.Low => "settings.graphics-preset.low",
            GraphicsPreset.Medium => "settings.graphics-preset.medium",
            GraphicsPreset.High => "settings.graphics-preset.high",
            GraphicsPreset.Custom => "settings.graphics-preset.custom",
            _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, null)
        };
    }

    private static string GetTextKey(AntiAliasing antiAliasing)
    {
        return antiAliasing switch
        {
            AntiAliasing.Off => "settings.anti-aliasing.off",
            AntiAliasing.Fxaa => "settings.anti-aliasing.fxaa",
            AntiAliasing.Smaa => "settings.anti-aliasing.smaa",
            AntiAliasing.Taa => "settings.anti-aliasing.taa",
            AntiAliasing.Msaa2X => "settings.anti-aliasing.msaa-2x",
            AntiAliasing.Msaa4X => "settings.anti-aliasing.msaa-4x",
            AntiAliasing.Msaa8X => "settings.anti-aliasing.msaa-8x",
            _ => throw new ArgumentOutOfRangeException(nameof(antiAliasing), antiAliasing, null)
        };
    }

    private static string GetTextKey(ShadowQuality quality)
    {
        return quality switch
        {
            ShadowQuality.Off => "settings.shadow-quality.off",
            ShadowQuality.Low => "settings.shadow-quality.low",
            ShadowQuality.Medium => "settings.shadow-quality.medium",
            ShadowQuality.High => "settings.shadow-quality.high",
            _ => throw new ArgumentOutOfRangeException(nameof(quality), quality, null)
        };
    }
}
