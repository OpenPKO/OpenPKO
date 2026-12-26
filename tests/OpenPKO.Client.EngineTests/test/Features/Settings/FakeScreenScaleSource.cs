using Top.Client.Features.Settings;

namespace Top.Client.EngineTests.Test.Features.Settings;

public class FakeScreenScaleSource : IScreenScaleSource
{
    public float Scale { get; set; } = 1f;

    public float GetScale(int screen)
    {
        return Scale;
    }
}
