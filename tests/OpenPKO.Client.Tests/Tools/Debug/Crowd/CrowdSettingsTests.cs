using NUnit.Framework;
using OpenPKO.Client.Tools.Debug.Crowd;

namespace OpenPKO.Client.Tests.Tools.Debug.Crowd;

public class CrowdSettingsTests
{
    [Test]
    public void Parse_reads_all_settings()
    {
        var settings = CrowdSettings.Parse(
            "count=1000,seed=7,area=circle,radius=35.5,walkers=20,effects=true,steps=idle,idle=30");

        Assert.That(settings, Is.EqualTo(new CrowdSettings(1000, 7, CrowdArea.Circle, 35.5f, 20, true,
            BenchmarkStep.Idle, 30)));
    }

    [Test]
    public void ParseScenes_reads_each_scene_of_the_list()
    {
        var scenes = CrowdSettings.ParseScenes("count=1000,effects=true; count=1000");

        Assert.That(scenes, Is.EqualTo(new[]
        {
            new CrowdSettings(Count: 1000, HasEffects: true),
            new CrowdSettings(Count: 1000)
        }));
    }

    [Test]
    public void ParseScenes_refuses_a_list_with_a_scene_that_is_not_valid()
    {
        Assert.That(CrowdSettings.ParseScenes("count=1000;count=many"), Is.Null);
    }

    [Test]
    public void ParseScenes_gives_one_default_scene_for_no_text()
    {
        Assert.That(CrowdSettings.ParseScenes(""), Is.EqualTo(new[] { new CrowdSettings() }));
    }

    [Test]
    public void Parse_keeps_the_defaults_of_missing_settings()
    {
        Assert.That(CrowdSettings.Parse("count=1000"), Is.EqualTo(new CrowdSettings(Count: 1000)));
    }

    [TestCase("count")]
    [TestCase("count=many")]
    [TestCase("count=-1")]
    [TestCase("walkers=101")]
    [TestCase("area=triangle")]
    [TestCase("area=5")]
    [TestCase("radius=0")]
    [TestCase("effects=yes")]
    [TestCase("steps=Walk")]
    [TestCase("steps=9")]
    [TestCase("idle=29")]
    [TestCase("idle=long")]
    [TestCase("idle=Infinity")]
    [TestCase("speed=3")]
    public void Parse_refuses_a_setting_that_is_not_valid(string text)
    {
        Assert.That(CrowdSettings.Parse(text), Is.Null);
    }
}
