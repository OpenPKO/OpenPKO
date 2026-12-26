using Godot;
using OpenPKO.Client.Messages.Play.Data;

namespace OpenPKO.Client.Features.Maps.Views;

public readonly record struct MapCharacter(CharacterState State, Vector2 Position, bool HasSceneEvent);
