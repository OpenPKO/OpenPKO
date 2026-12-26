using Godot;

namespace OpenPKO.Client.Features.Lobby.Create;

public record StartingCity(string Birthplace, string TextKey, string PiecePath, Vector2 PiecePosition, int Layer);
