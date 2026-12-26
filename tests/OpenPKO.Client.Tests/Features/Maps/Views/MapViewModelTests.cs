using System.Collections.Generic;
using System.Linq;
using Godot;
using NUnit.Framework;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Maps;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Tests.Features.Maps.Views;

public class MapViewModelTests
{
    private const float ViewSize = 160f;

    private static readonly Vector2 SquareView = new Vector2(ViewSize, ViewSize);

    private static readonly Vector2 MapWindowSize = new Vector2(818f, 560f);

    private static readonly Vector2 PlayerPosition = new Vector2(2232f, 2760f);

    private static readonly MapPlayer Player = new MapPlayer(PlayerPosition, 20f, TeamLeaderId: 0, Side: 0, Level: 5);

    [TestCase(96f)]
    [TestCase(192f)]
    [TestCase(384f)]
    public void A_click_at_a_view_point_gives_the_map_point_under_it(float across)
    {
        var view = CreateView(across);

        Assert.That(view.ToMapPoint(new Vector2(ViewSize / 2f, ViewSize / 2f)), Is.EqualTo(PlayerPosition));
        Assert.That(view.ToMapPoint(Vector2.Zero), Is.EqualTo(PlayerPosition - new Vector2(across / 2f, across / 2f)));
        Assert.That(view.ToMapPoint(new Vector2(ViewSize, 40f)),
            Is.EqualTo(PlayerPosition + new Vector2(across / 2f, -across / 4f)));
    }

    [Test]
    public void The_view_needs_only_the_baked_images_that_it_covers()
    {
        var images = new MapImages("maps/garner",
            new HashSet<Vector2I> { new(7, 9), new(8, 9), new(9, 9), new(8, 10), new(12, 12) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(4096, 4096))
        {
            Centre = new Vector2(2058f, 2432f), Across = 96f, Size = SquareView
        };

        var areas = view.FindImages();

        Assert.That(areas.Select(area => area.Path),
            Is.EquivalentTo(new[] { "maps/garner/detail_7_9.webp", "maps/garner/detail_8_9.webp" }));
        Assert.That(areas.Single(area => area.Path == "maps/garner/detail_8_9.webp").Rect,
            Is.EqualTo(new Rect2(view.ToViewPoint(new Vector2(2048f, 2304f)), new Vector2(256f, 256f) * (ViewSize / 96f))));
    }

    [Test]
    public void An_image_at_the_map_edge_covers_only_the_tiles_of_the_map()
    {
        var images = new MapImages("maps/lobby", new HashSet<Vector2I> { new(0, 0) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(100, 60))
        {
            Centre = new Vector2(50f, 30f), Across = 160f, Size = SquareView
        };

        Assert.That(view.FindImages().Single().Rect.Size, Is.EqualTo(new Vector2(100f, 60f)));
    }

    [Test]
    public void A_margin_adds_the_images_next_to_the_view()
    {
        var images = new MapImages("maps/garner", new HashSet<Vector2I> { new(8, 9), new(9, 9) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(4096, 4096))
        {
            Centre = new Vector2(2250f, 2432f), Across = 96f, Size = SquareView
        };

        Assert.That(view.FindImages().Select(area => area.Path), Is.EqualTo(new[] { "maps/garner/detail_8_9.webp" }));
        Assert.That(view.FindImages(32f).Select(area => area.Path),
            Is.EquivalentTo(new[] { "maps/garner/detail_8_9.webp", "maps/garner/detail_9_9.webp" }));
    }

    [TestCase(2f)]
    [TestCase(1f)]
    [TestCase(0.5f)]
    public void A_click_on_the_map_window_gives_the_map_point_under_it(float scale)
    {
        var view = CreateMapWindowView(scale);

        Assert.That(view.ToMapPoint(MapWindowSize / 2f), Is.EqualTo(PlayerPosition));
        Assert.That(view.ToMapPoint(Vector2.Zero), Is.EqualTo(PlayerPosition - (MapWindowSize / 2f / scale)));
        Assert.That(view.ToMapPoint(new Vector2(818f, 140f)),
            Is.EqualTo(PlayerPosition + new Vector2(409f / scale, -140f / scale)));
    }

    [Test]
    public void The_map_window_at_its_lowest_zoom_shows_the_full_map()
    {
        var view = CreateMapWindowView(1f);

        view.Scale = view.FitScale;
        view.ClampCentre();

        Assert.That(view.FitScale, Is.EqualTo(560f / 4096f));
        Assert.That(view.Centre, Is.EqualTo(new Vector2(2048f, 2048f)));
        Assert.That(view.ToMapPoint(new Vector2(409f, 0f)), Is.EqualTo(new Vector2(2048f, 0f)));
        Assert.That(view.ToMapPoint(new Vector2(409f, 560f)), Is.EqualTo(new Vector2(2048f, 4096f)));
    }

    [Test]
    public void The_map_window_zooms_from_the_full_map_to_the_bake_resolution_in_steps_of_two()
    {
        Assert.That(CreateMapWindowView(1f).ListScales(2f), Is.EqualTo(new[] { 560f / 4096f, 0.25f, 0.5f, 1f, 2f }));
    }

    [Test]
    public void A_map_that_fits_the_map_window_at_the_bake_resolution_has_one_zoom()
    {
        var view = new MapViewModel(new MapImages("maps/lobby", new HashSet<Vector2I>(), hasOverview: false), new Vector2I(100, 60))
        {
            Size = MapWindowSize, Scale = 1f
        };

        Assert.That(view.ListScales(2f), Is.EqualTo(new[] { 2f }));
    }

    [Test]
    public void A_view_centre_near_the_map_edge_moves_so_that_the_view_stays_on_the_map()
    {
        var view = CreateMapWindowView(2f);

        view.Centre = new Vector2(30f, 4090f);
        view.ClampCentre();

        Assert.That(view.Centre, Is.EqualTo(new Vector2(204.5f, 3956f)));
    }

    [Test]
    public void The_map_window_needs_only_the_detail_images_in_its_wide_view()
    {
        var images = new MapImages("maps/garner",
            new HashSet<Vector2I> { new(6, 9), new(7, 9), new(8, 9), new(9, 9), new(8, 8), new(8, 10) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(4096, 4096))
        {
            Centre = new Vector2(2048f, 2432f), Size = MapWindowSize, Scale = 2f
        };

        Assert.That(view.FindImages().Select(area => area.Path),
            Is.EquivalentTo(new[]
            {
                "maps/garner/detail_7_9.webp", "maps/garner/detail_8_9.webp", "maps/garner/detail_8_8.webp",
                "maps/garner/detail_8_10.webp"
            }));
    }

    [Test]
    public void Under_the_detail_scale_the_map_window_needs_only_the_overview_in_whole_overview_pixels()
    {
        var images = new MapImages("maps/lobby", new HashSet<Vector2I> { new(0, 0) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(101, 60))
        {
            Centre = new Vector2(50f, 30f), Size = MapWindowSize, Scale = 0.5f
        };

        Assert.That(view.FindImagesOverOverview(1f), Is.EqualTo(new[]
        {
            new MapImageArea("maps/lobby/overview.webp",
                new Rect2(view.ToViewPoint(Vector2.Zero), new Vector2(104f, 60f) * 0.5f))
        }));
    }

    [Test]
    public void From_the_detail_scale_the_detail_images_draw_over_the_overview()
    {
        var images = new MapImages("maps/lobby", new HashSet<Vector2I> { new(0, 0) }, hasOverview: true);
        var view = new MapViewModel(images, new Vector2I(101, 60))
        {
            Centre = new Vector2(50f, 30f), Size = MapWindowSize, Scale = 1f
        };

        Assert.That(view.FindImagesOverOverview(1f).Select(area => area.Path),
            Is.EqualTo(new[] { "maps/lobby/overview.webp", "maps/lobby/detail_0_0.webp" }));
    }

    [Test]
    public void A_map_with_no_overview_needs_only_its_detail_images()
    {
        var images = new MapImages("maps/lobby", new HashSet<Vector2I> { new(0, 0) }, hasOverview: false);
        var view = new MapViewModel(images, new Vector2I(100, 60))
        {
            Centre = new Vector2(50f, 30f), Size = MapWindowSize, Scale = 1f
        };

        Assert.That(view.FindImagesOverOverview(1f).Select(area => area.Path),
            Is.EqualTo(new[] { "maps/lobby/detail_0_0.webp" }));
    }

    [Test]
    public void A_zoom_step_close_to_the_full_map_zoom_merges_into_it()
    {
        var view = new MapViewModel(new MapImages("maps/garner", new HashSet<Vector2I>(), hasOverview: false),
            new Vector2I(2249, 2249)) { Size = MapWindowSize, Scale = 1f };

        Assert.That(view.ListScales(2f), Is.EqualTo(new[] { 560f / 2249f, 0.5f, 1f, 2f }));
    }

    [Test]
    public void Only_a_point_on_the_map_is_a_map_point()
    {
        var view = CreateMapWindowView(1f);

        Assert.That(view.Contains(new Vector2(0f, 4095.5f)), Is.True);
        Assert.That(view.Contains(new Vector2(-1f, 20f)), Is.False);
        Assert.That(view.Contains(new Vector2(20f, 4096f)), Is.False);
    }

    [TestCase(7, 7)]
    [TestCase(15, 15)]
    [TestCase(0, 10)]
    [TestCase(16, 10)]
    public void An_npc_that_the_client_has_shows_the_role_of_its_packet_npc_type(int npcType, int role)
    {
        var npc = CreateCharacter(1, CharacterControlType.Npc) with { NpcType = npcType };

        var marker = PlaceOne(new MapCharacter(npc, PlayerPosition + new Vector2(10f, 0f), HasSceneEvent: false));

        Assert.That(marker.Kind, Is.EqualTo(MapMarkerKind.Npc));
        Assert.That(marker.Role, Is.EqualTo(role));
    }

    [TestCase(CharacterControlType.Monster, MapMarkerKind.Monster)]
    [TestCase(CharacterControlType.MonsterTree, MapMarkerKind.Resource)]
    [TestCase(CharacterControlType.MonsterDeadShip, MapMarkerKind.Resource)]
    [TestCase(CharacterControlType.PlayerPet, MapMarkerKind.Pet)]
    [TestCase(CharacterControlType.Player, MapMarkerKind.OtherPlayer)]
    public void A_character_shows_the_dot_of_its_control_type(CharacterControlType controlType, MapMarkerKind kind)
    {
        var marker = PlaceOne(new MapCharacter(CreateCharacter(1, controlType), PlayerPosition, HasSceneEvent: false));

        Assert.That(marker.Kind, Is.EqualTo(kind));
    }

    [Test]
    public void A_player_in_the_party_of_the_player_shows_the_party_dot()
    {
        var member = CreateCharacter(2, CharacterControlType.Player) with { TeamLeaderId = 5 };
        var stranger = CreateCharacter(3, CharacterControlType.Player) with { TeamLeaderId = 9 };

        var markers = CreateView(96f).PlaceMarkers(Player with { TeamLeaderId = 5 },
            [new MapCharacter(member, PlayerPosition, false), new MapCharacter(stranger, PlayerPosition, false)], null);

        Assert.That(markers.Select(marker => marker.Kind),
            Is.EqualTo(new[] { MapMarkerKind.PartyMember, MapMarkerKind.OtherPlayer, MapMarkerKind.Player }));
    }

    [Test]
    public void In_a_side_fight_the_side_colours_replace_the_party_colours()
    {
        var friend = CreateCharacter(2, CharacterControlType.Player) with { Side = 1, TeamLeaderId = 9 };
        var enemy = CreateCharacter(3, CharacterControlType.Player) with { Side = 2, TeamLeaderId = 5 };

        var markers = CreateView(96f).PlaceMarkers(Player with { Side = 1, TeamLeaderId = 5 },
            [new MapCharacter(friend, PlayerPosition, false), new MapCharacter(enemy, PlayerPosition, false)], null);

        Assert.That(markers.Select(marker => marker.Kind),
            Is.EqualTo(new[] { MapMarkerKind.SameSide, MapMarkerKind.EnemySide, MapMarkerKind.Player }));
    }

    [Test]
    public void An_event_character_and_a_character_out_of_the_view_show_no_marker()
    {
        var view = CreateView(96f);
        var dock = new MapCharacter(CreateCharacter(2, CharacterControlType.Npc), PlayerPosition, HasSceneEvent: true);
        var far = new MapCharacter(CreateCharacter(3, CharacterControlType.Monster),
            PlayerPosition + new Vector2(46f, 0f), HasSceneEvent: false);

        var markers = view.PlaceMarkers(Player, [dock, far], null);

        Assert.That(markers.Select(marker => marker.Kind), Is.EqualTo(new[] { MapMarkerKind.Player }));
    }

    [Test]
    public void The_player_arrow_comes_last_with_the_yaw_and_the_walk_target_has_a_marker()
    {
        var view = CreateView(96f);
        var target = PlayerPosition + new Vector2(-12f, 30f);

        var markers = view.PlaceMarkers(Player, [], target);

        Assert.That(markers, Is.EqualTo(new[]
        {
            new MapMarker(MapMarkerKind.WalkTarget, view.ToViewPoint(target)),
            new MapMarker(MapMarkerKind.Player, new Vector2(ViewSize / 2f, ViewSize / 2f), Heading: 20f)
        }));
    }

    [Test]
    public void The_camera_cone_comes_right_before_the_player_arrow_with_the_camera_yaw()
    {
        var view = CreateView(96f);
        var target = PlayerPosition + new Vector2(-12f, 30f);

        var markers = view.PlaceMarkers(Player, [], target, cameraYaw: 135f);

        Assert.That(markers, Is.EqualTo(new[]
        {
            new MapMarker(MapMarkerKind.WalkTarget, view.ToViewPoint(target)),
            new MapMarker(MapMarkerKind.CameraCone, new Vector2(ViewSize / 2f, ViewSize / 2f), Heading: 135f),
            new MapMarker(MapMarkerKind.Player, new Vector2(ViewSize / 2f, ViewSize / 2f), Heading: 20f)
        }));
    }

    [Test]
    public void Without_a_camera_yaw_there_is_no_camera_cone()
    {
        var markers = CreateView(96f).PlaceMarkers(Player, [], null);

        Assert.That(markers.Select(marker => marker.Kind), Has.No.Member(MapMarkerKind.CameraCone));
    }

    [Test]
    public void A_far_npc_from_the_table_shows_the_generic_icon_and_an_npc_that_the_client_has_shows_its_role()
    {
        var near = CreateCharacter(2, CharacterControlType.Npc) with { Name = "Blacksmith - Goldie", NpcType = 1 };
        var view = CreateMapWindowView(1f);
        view.Npcs =
        [
            new NpcEntry { Name = "Blacksmith - Goldie", Position = new Float2(2193f, 2706f) },
            new NpcEntry { Name = "Trader - Chiroro", Position = new Float2(2331f, 2821f) },
        ];

        var markers = view.PlaceMarkers(Player, [new MapCharacter(near, new Vector2(2193f, 2706f), false)], null);

        Assert.That(markers, Is.EqualTo(new[]
        {
            new MapMarker(MapMarkerKind.GenericNpc, view.ToViewPoint(new Vector2(2331f, 2821f)),
                Name: "Trader - Chiroro"),
            new MapMarker(MapMarkerKind.Npc, view.ToViewPoint(new Vector2(2193f, 2706f)), 1,
                Name: "Blacksmith - Goldie"),
            new MapMarker(MapMarkerKind.Player, MapWindowSize / 2f, Heading: 20f),
        }));
    }

    [Test]
    public void The_npc_under_the_cursor_gives_its_name()
    {
        var view = CreateMapWindowView(1f);
        view.Npcs = [new NpcEntry { Name = "Trader - Chiroro", Position = new Float2(2331f, 2821f) }];
        view.PlaceMarkers(Player, [], null);
        var icon = view.ToViewPoint(new Vector2(2331f, 2821f));

        Assert.That(view.FindNpcAt(icon + new Vector2(5f, -5f))?.Name, Is.EqualTo("Trader - Chiroro"));
        Assert.That(view.FindNpcAt(icon + new Vector2(12f, 0f)), Is.Null);
    }

    [TestCase(5, LevelColor.Even)]
    [TestCase(1, LevelColor.Higher)]
    [TestCase(20, LevelColor.Lowest)]
    public void The_spawn_area_under_the_cursor_has_the_colour_of_its_strongest_monster_against_the_player(
        int playerLevel, LevelColor color)
    {
        var view = CreateMapWindowView(1f);
        IReadOnlyList<MapMonster> monsters = [new MapMonster("Mystic Flower", 4), new MapMonster("Greedy Shroom", 6)];
        view.SpawnAreas =
        [
            new MapSpawnArea(new Rect2(2150f, 2528f, 140f, 148f), monsters),
            new MapSpawnArea(new Rect2(2150f, 2528f, 300f, 300f), [new MapMonster("Wolf", 30)]),
        ];

        var hover = view.FindSpawnArea(view.ToViewPoint(new Vector2(2230f, 2650f)), playerLevel);

        Assert.That(hover?.Rect, Is.EqualTo(new Rect2(view.ToViewPoint(new Vector2(2150f, 2528f)), 140f, 148f)));
        Assert.That(hover?.Color, Is.EqualTo(color));
        Assert.That(hover?.Monsters, Is.EqualTo(monsters));
    }

    [Test]
    public void A_point_out_of_every_spawn_area_has_no_spawn_area()
    {
        var view = CreateMapWindowView(1f);
        view.SpawnAreas = [new MapSpawnArea(new Rect2(2150f, 2528f, 140f, 148f), [new MapMonster("Wolf", 3)])];

        Assert.That(view.FindSpawnArea(view.ToViewPoint(new Vector2(2100f, 2650f)), 5), Is.Null);
    }

    [Test]
    public void The_map_window_shows_every_spawn_area_in_the_view_in_its_level_colour()
    {
        var view = CreateMapWindowView(1f);
        view.SpawnAreas =
        [
            new MapSpawnArea(new Rect2(2150f, 2528f, 140f, 148f), [new MapMonster("Mystic Flower", 4)]),
            new MapSpawnArea(new Rect2(100f, 100f, 50f, 50f), [new MapMonster("Wolf", 30)]),
        ];

        Assert.That(view.PlaceSpawnAreas(5), Is.EqualTo(new[]
        {
            new MapPlacedSpawnArea(new Rect2(view.ToViewPoint(new Vector2(2150f, 2528f)), 140f, 148f), LevelColor.Even,
                view.SpawnAreas[0].Monsters),
        }), "a spawn area out of the view is not placed");
    }

    [Test]
    public void With_no_layer_there_are_no_area_names_far_npcs_or_spawn_areas()
    {
        var map = new MapFile(4096, 4096, 16);
        map.AreaLabels.Add(new AreaLabel(1, 2233, 2742));
        using var grid = WrittenMap.Read(map);
        var near = CreateCharacter(2, CharacterControlType.Npc) with { Name = "Blacksmith - Goldie", NpcType = 1 };
        var view = CreateMapWindowView(1f);
        view.AreaLabels = MapAreaLabel.List(grid, new AreaTable([new AreaEntry { Id = 1, Name = "Argent City" }]));
        view.Npcs =
        [
            new NpcEntry { Name = "Blacksmith - Goldie", Position = new Float2(2193f, 2706f) },
            new NpcEntry { Name = "Trader - Chiroro", Position = new Float2(2331f, 2821f) },
        ];
        view.SpawnAreas = [new MapSpawnArea(new Rect2(2150f, 2528f, 140f, 148f), [new MapMonster("Wolf", 3)])];
        view.Layers = new HashSet<MapLayer>();

        var markers = view.PlaceMarkers(Player, [new MapCharacter(near, new Vector2(2193f, 2706f), false)], null);

        Assert.That(view.PlaceAreaLabels(), Is.Empty);
        Assert.That(markers.Select(marker => marker.Kind), Is.EqualTo(new[] { MapMarkerKind.Npc, MapMarkerKind.Player }),
            "an npc that the client has stays");
        Assert.That(view.PlaceSpawnAreas(5), Is.Empty);
        Assert.That(view.FindSpawnArea(view.ToViewPoint(new Vector2(2230f, 2650f)), 5), Is.Null);
    }

    [Test]
    public void An_area_label_shows_the_area_name_at_the_label_point_of_the_map_header()
    {
        var map = new MapFile(4096, 4096, 16);
        map.AreaLabels.AddRange([new AreaLabel(1, 2233, 2742), new AreaLabel(2, 2060, 2620), new AreaLabel(3, 10, 10)]);
        using var grid = WrittenMap.Read(map);
        var areas = new AreaTable([
            new AreaEntry { Id = 1, Name = "Argent City", Kind = AreaKind.City },
            new AreaEntry { Id = 2, Name = "Outskirt of Argent City" },
            new AreaEntry { Id = 3, Name = "" },
        ]);
        var view = CreateMapWindowView(1f);
        view.AreaLabels = MapAreaLabel.List(grid, areas);

        Assert.That(view.PlaceAreaLabels(), Is.EqualTo(new[]
        {
            new MapAreaLabel("Argent City", view.ToViewPoint(new Vector2(2233.5f, 2742.5f)), IsCity: true),
            new MapAreaLabel("Outskirt of Argent City", view.ToViewPoint(new Vector2(2060.5f, 2620.5f)), IsCity: false),
        }), "an area with no name has no label");
    }

    [Test]
    public void A_quest_point_in_the_view_shows_a_quest_marker_before_the_walk_target()
    {
        var view = CreateMapWindowView(1f);
        view.QuestPoints = [new Vector2(2250f, 2770f), new Vector2(100f, 100f)];

        var markers = view.PlaceMarkers(Player, [], new Vector2(2240f, 2760f));

        Assert.That(markers, Is.EqualTo(new[]
        {
            new MapMarker(MapMarkerKind.Quest, view.ToViewPoint(new Vector2(2250f, 2770f))),
            new MapMarker(MapMarkerKind.WalkTarget, view.ToViewPoint(new Vector2(2240f, 2760f))),
            new MapMarker(MapMarkerKind.Player, MapWindowSize / 2f, Heading: 20f),
        }), "a quest point out of the view has no marker");
    }

    [Test]
    public void A_click_on_a_quest_marker_gives_its_point_and_a_click_next_to_it_gives_the_point_under_the_click()
    {
        var view = CreateMapWindowView(1f);
        var questPoint = new Vector2(2250f, 2770f);
        view.QuestPoints = [questPoint];
        view.PlaceMarkers(Player, [], null);
        var marker = view.ToViewPoint(questPoint);

        Assert.That(view.FindClickTarget(marker + new Vector2(4f, -4f)), Is.EqualTo(questPoint));
        Assert.That(view.FindClickTarget(marker + new Vector2(20f, 0f)), Is.EqualTo(questPoint + new Vector2(20f, 0f)));
    }

    private static MapMarker PlaceOne(MapCharacter character)
    {
        return CreateView(96f).PlaceMarkers(Player, [character], null)[0];
    }

    private static MapViewModel CreateView(float across)
    {
        return new MapViewModel(new MapImages("maps/garner", new HashSet<Vector2I>(), hasOverview: false), new Vector2I(4096, 4096))
        {
            Centre = PlayerPosition, Across = across, Size = SquareView
        };
    }

    private static MapViewModel CreateMapWindowView(float scale)
    {
        return new MapViewModel(new MapImages("maps/garner", new HashSet<Vector2I>(), hasOverview: false), new Vector2I(4096, 4096))
        {
            Centre = PlayerPosition, Size = MapWindowSize, Scale = scale
        };
    }

    private static CharacterState CreateCharacter(uint worldId, CharacterControlType controlType)
    {
        return new CharacterState(worldId, controlType, 1, $"Character {worldId}", System.Numerics.Vector2.Zero, 0, 0, 0, 0,
            string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 0, 0f, null, null, 0, string.Empty);
    }
}
