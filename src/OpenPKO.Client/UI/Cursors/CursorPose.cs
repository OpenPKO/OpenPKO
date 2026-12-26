using Godot;

namespace OpenPKO.Client.UI.Cursors;

public readonly record struct CursorPose(int FrameIndex, Vector2I Hotspot);
