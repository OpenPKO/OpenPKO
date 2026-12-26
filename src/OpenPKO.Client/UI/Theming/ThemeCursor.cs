using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.UI.Theming;

public record ThemeCursor(
    string ImagePath,
    Vector2I FrameSize,
    IReadOnlyList<Vector2I> Hotspots,
    IReadOnlyList<int>? Steps,
    IReadOnlyList<int>? Durations);
