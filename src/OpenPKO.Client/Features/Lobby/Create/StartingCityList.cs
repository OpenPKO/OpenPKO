using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Lobby.Create;

public static class StartingCityList
{
    private const string AssetsPath = "res://Features/Lobby/Create/Assets/";

    public static readonly Vector2 MapSize = new(851f, 674f);

    public static readonly IReadOnlyList<StartingCity> Cities =
    [
        new StartingCity("Argent City", "argent", AssetsPath + "city_argent.png", new Vector2(0f, 1f), 1),
        new StartingCity("Shaitan City", "shaitan", AssetsPath + "city_shaitan.png", new Vector2(229f, 309f), 0),
        new StartingCity("Icicle Castle", "icicle", AssetsPath + "city_icicle.png", new Vector2(80f, 0f), 2),
    ];

    public static StartingCity DefaultCity => Cities[0];
}
