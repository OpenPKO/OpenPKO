using System.IO;
using NUnit.Framework;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Settings;
using GpuType = Godot.RenderingDevice.DeviceType;

namespace OpenPKO.Client.Tests.Features.Settings;

public class GraphicsSettingsTests
{
    private string _path = null!;

    [SetUp]
    public void CreateTempPath()
    {
        _path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    }

    [TearDown]
    public void RemoveTempFile()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    [TestCase(GpuType.DiscreteGpu, AntiAliasing.Msaa4X, ShadowQuality.High)]
    [TestCase(GpuType.IntegratedGpu, AntiAliasing.Smaa, ShadowQuality.Medium)]
    [TestCase(GpuType.VirtualGpu, AntiAliasing.Smaa, ShadowQuality.Medium)]
    [TestCase(GpuType.Cpu, AntiAliasing.Smaa, ShadowQuality.Medium)]
    [TestCase(GpuType.Other, AntiAliasing.Smaa, ShadowQuality.Medium)]
    public void The_default_graphics_settings_come_from_the_gpu_type(
        GpuType gpuType, AntiAliasing antiAliasing, ShadowQuality shadowQuality)
    {
        Assert.That(GraphicsSettings.GetDefault(gpuType),
            Is.EqualTo(new GraphicsSettings(antiAliasing, 100, shadowQuality)));
    }

    [TestCase(GraphicsPreset.Low, AntiAliasing.Fxaa, 75, ShadowQuality.Low)]
    [TestCase(GraphicsPreset.Medium, AntiAliasing.Smaa, 100, ShadowQuality.Medium)]
    [TestCase(GraphicsPreset.High, AntiAliasing.Msaa4X, 100, ShadowQuality.High)]
    public void A_preset_sets_its_three_graphics_settings_and_they_are_read_again_after_a_restart(
        GraphicsPreset preset, AntiAliasing antiAliasing, int renderScale, ShadowQuality shadowQuality)
    {
        var settings = new ClientSettings(_path);
        settings.ChangeAntiAliasing(AntiAliasing.Taa);
        settings.ChangeRenderScale(50);

        GraphicsSettings.ChangePreset(settings, preset);

        var restarted = new ClientSettings(_path);
        Assert.That(restarted.AntiAliasing, Is.EqualTo(antiAliasing));
        Assert.That(restarted.RenderScale, Is.EqualTo(renderScale));
        Assert.That(restarted.ShadowQuality, Is.EqualTo(shadowQuality));
        Assert.That(GraphicsSettings.FindPreset(restarted), Is.EqualTo(preset));
        Assert.That(GraphicsSettings.FindPreset(settings), Is.EqualTo(preset));
    }

    [Test]
    public void A_change_of_one_graphics_setting_by_hand_gives_custom()
    {
        var settings = new ClientSettings(_path);
        GraphicsSettings.ChangePreset(settings, GraphicsPreset.High);

        settings.ChangeRenderScale(90);

        Assert.That(GraphicsSettings.FindPreset(settings), Is.EqualTo(GraphicsPreset.Custom));
        Assert.That(GraphicsSettings.FindPreset(new ClientSettings(_path)),
            Is.EqualTo(GraphicsPreset.Custom));
    }

    [Test]
    public void Changes_by_hand_that_match_a_preset_give_that_preset()
    {
        var settings = new ClientSettings(_path);
        settings.ChangeShadowQuality(ShadowQuality.High);

        settings.ChangeAntiAliasing(AntiAliasing.Fxaa);
        settings.ChangeRenderScale(75);

        Assert.That(GraphicsSettings.FindPreset(settings), Is.EqualTo(GraphicsPreset.Custom));

        settings.ChangeShadowQuality(ShadowQuality.Low);

        Assert.That(GraphicsSettings.FindPreset(settings), Is.EqualTo(GraphicsPreset.Low));
    }
}
