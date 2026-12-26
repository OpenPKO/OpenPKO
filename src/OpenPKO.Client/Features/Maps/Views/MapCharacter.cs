using Godot;
using Top.Client.Messages.Play.Data;

namespace Top.Client.Features.Maps.Views;

public readonly record struct MapCharacter(CharacterState State, Vector2 Position, bool HasSceneEvent);
