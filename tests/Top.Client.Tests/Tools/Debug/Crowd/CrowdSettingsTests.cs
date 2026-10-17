using NUnit.Framework;
using Top.Client.Tools.Debug.Crowd;

namespace Top.Client.Tests.Tools.Debug.Crowd;

public class CrowdSettingsTests
{
    [Test]
    public void Parse_reads_all_settings()
    {
        var settings = CrowdSettings.Parse("count=1000,seed=7,area=circle,radius=35.5,walkers=20");

        Assert.That(settings, Is.EqualTo(new CrowdSettings(1000, 7, CrowdArea.Circle, 35.5f, 20)));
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
    [TestCase("speed=3")]
    public void Parse_refuses_a_setting_that_is_not_valid(string text)
    {
        Assert.That(CrowdSettings.Parse(text), Is.Null);
    }
}
