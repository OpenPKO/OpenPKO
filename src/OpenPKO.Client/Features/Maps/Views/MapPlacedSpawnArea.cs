using System.Collections.Generic;
using Godot;
using Top.Client.Features.Characters;

namespace Top.Client.Features.Maps.Views;

public record MapPlacedSpawnArea(Rect2 Rect, LevelColor Color, IReadOnlyList<MapMonster> Monsters);
