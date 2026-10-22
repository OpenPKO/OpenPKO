using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.Characters;

public partial class NameplateAtlasTexture : ImageTexture
{
    public IReadOnlyList<LevelDigit> Digits { get; init; } = [];

    public float Ascent { get; init; }

    public float Descent { get; init; }

    public record LevelDigit(Rect2 Region, Vector2 Offset, float Advance);
}
