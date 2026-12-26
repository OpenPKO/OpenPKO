using Godot;

namespace OpenPKO.Client.Features.Settings;

public class DisplayServerScreenScaleSource : IScreenScaleSource
{
    public float GetScale(int screen)
    {
        return DisplayServer.ScreenGetScale(screen);
    }
}
