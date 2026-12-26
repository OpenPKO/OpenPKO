using Godot;

namespace OpenPKO.Client.Features.Maps.Views;

public readonly record struct MapPlayer(Vector2 Position, float Yaw, uint TeamLeaderId, int Side, int Level);
