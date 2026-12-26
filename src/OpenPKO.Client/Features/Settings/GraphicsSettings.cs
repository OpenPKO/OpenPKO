using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.Features.Settings;

public record GraphicsSettings(AntiAliasing AntiAliasing, int RenderScale, ShadowQuality ShadowQuality)
{
    private static readonly Dictionary<GraphicsPreset, GraphicsSettings> Presets =
        new Dictionary<GraphicsPreset, GraphicsSettings>
        {
            [GraphicsPreset.Low] = new GraphicsSettings(AntiAliasing.Fxaa, 75, ShadowQuality.Low),
            [GraphicsPreset.Medium] = new GraphicsSettings(AntiAliasing.Smaa, 100, ShadowQuality.Medium),
            [GraphicsPreset.High] = new GraphicsSettings(AntiAliasing.Msaa4X, 100, ShadowQuality.High)
        };

    public static GraphicsSettings GetDefault(RenderingDevice.DeviceType gpuType)
    {
        return Presets[gpuType == RenderingDevice.DeviceType.DiscreteGpu ? GraphicsPreset.High : GraphicsPreset.Medium];
    }

    public static GraphicsPreset FindPreset(ClientSettings settings)
    {
        var graphics = new GraphicsSettings(settings.AntiAliasing, settings.RenderScale, settings.ShadowQuality);

        foreach (var (preset, presetGraphics) in Presets)
        {
            if (presetGraphics == graphics)
            {
                return preset;
            }
        }

        return GraphicsPreset.Custom;
    }

    public static void ChangePreset(ClientSettings settings, GraphicsPreset preset)
    {
        var graphics = Presets[preset];

        settings.ChangeAntiAliasing(graphics.AntiAliasing);
        settings.ChangeRenderScale(graphics.RenderScale);
        settings.ChangeShadowQuality(graphics.ShadowQuality);
    }
}
