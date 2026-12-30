using Godot;

namespace OpenPKO.Client.EngineTests.Test;

/// <summary>
/// Gives the root window the size from the project settings. Headless Godot
/// ignores that size and leaves the window at 64x64, which is too small for
/// the UI.
/// </summary>
public partial class RootWindowSize : Node
{
    public override void _EnterTree()
    {
        GetWindow().Size = new Vector2I(
            ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32(),
            ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32());
    }
}
