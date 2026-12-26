using System.Collections.Generic;
using Godot;
using OpenPKO.Client.Features.Characters;

namespace OpenPKO.Client.Features.Maps.Views;

public record MapPlacedSpawnArea(Rect2 Rect, LevelColor Color, IReadOnlyList<MapMonster> Monsters);
