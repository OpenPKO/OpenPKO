using Godot;

namespace OpenPKO.Client.Features.Maps.Views;

public readonly record struct MapMarker(MapMarkerKind Kind, Vector2 Position, int Role = 0, float Heading = 0f,
    string? Name = null);
