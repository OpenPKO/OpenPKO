using Godot;
using OpenPKO.Client.Core;

namespace OpenPKO.Client.Features.Settings;

public partial class Graphics : Node
{
    private const int FullRenderScale = 100;

    private const int ShadowAtlasSize = 4096;

    private const int HighShadowAtlasSize = 8192;

    private const bool IsShadowAtlas16Bits = true;

    private ClientSettings _settings = null!;

    private Viewport _viewport = null!;

    public void Setup(ClientSettings settings)
    {
        _settings = settings;
    }

    public override void _EnterTree()
    {
        _viewport = GetViewport();

        ApplyAntiAliasing();
        ApplyRenderScale();
        ApplyRendererShadows();

        _settings.AntiAliasingChanged += ApplyAntiAliasing;
        _settings.RenderScaleChanged += ApplyRenderScale;
        _settings.ShadowQualityChanged += ApplyRendererShadows;
    }

    public override void _ExitTree()
    {
        _settings.AntiAliasingChanged -= ApplyAntiAliasing;
        _settings.RenderScaleChanged -= ApplyRenderScale;
        _settings.ShadowQualityChanged -= ApplyRendererShadows;
    }

    private void ApplyAntiAliasing()
    {
        var antiAliasing = _settings.AntiAliasing;

        _viewport.Msaa3D = antiAliasing switch
        {
            AntiAliasing.Msaa2X => Viewport.Msaa.Msaa2X,
            AntiAliasing.Msaa4X => Viewport.Msaa.Msaa4X,
            AntiAliasing.Msaa8X => Viewport.Msaa.Msaa8X,
            _ => Viewport.Msaa.Disabled
        };
        _viewport.ScreenSpaceAA = antiAliasing switch
        {
            AntiAliasing.Fxaa => Viewport.ScreenSpaceAAEnum.Fxaa,
            AntiAliasing.Smaa => Viewport.ScreenSpaceAAEnum.Smaa,
            _ => Viewport.ScreenSpaceAAEnum.Disabled
        };
        _viewport.UseTaa = antiAliasing == AntiAliasing.Taa;
    }

    private void ApplyRenderScale()
    {
        var isScaled = _settings.RenderScale < FullRenderScale;

        _viewport.Scaling3DMode = isScaled ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear;
        _viewport.Scaling3DScale = isScaled ? _settings.RenderScale / (float)FullRenderScale : 1;
    }

    private void ApplyRendererShadows()
    {
        var quality = _settings.ShadowQuality;

        RenderingServer.DirectionalSoftShadowFilterSetQuality(quality switch
        {
            ShadowQuality.Medium => RenderingServer.ShadowQuality.SoftMedium,
            ShadowQuality.High => RenderingServer.ShadowQuality.SoftUltra,
            _ => RenderingServer.ShadowQuality.SoftVeryLow
        });
        RenderingServer.DirectionalShadowAtlasSetSize(
            quality == ShadowQuality.High ? HighShadowAtlasSize : ShadowAtlasSize, IsShadowAtlas16Bits);
    }
}
