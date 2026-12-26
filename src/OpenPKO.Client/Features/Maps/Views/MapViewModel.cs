using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Contracts.Tables.World;

namespace OpenPKO.Client.Features.Maps.Views;

public class MapViewModel(MapImages images, Vector2I mapSize)
{
    private const float EdgeMargin = 6f;

    private const float AreaLabelMargin = 80f;

    private const float NpcIconRadius = 9f;

    private const float QuestMarkerRadius = 8f;

    private const int RoleCount = 15;

    private const int DefaultRole = 10;

    private const float SmallestZoomStep = 1.5f;

    private const int NoTeam = 0;

    private const int NoSide = 0;

    private static readonly HashSet<int> PetTypeIds = [929, 930, 931, 932];

    private readonly List<MapMarker> _markers = [];

    private readonly List<MapAreaLabel> _areaLabels = [];

    private readonly List<MapCharacter> _shownCharacters = [];

    private readonly HashSet<string> _npcNames = [];

    private readonly List<MapPlacedSpawnArea> _spawnAreas = [];

    public IReadOnlyList<MapAreaLabel> AreaLabels { get; set; } = [];

    public IReadOnlyList<NpcEntry> Npcs { get; set; } = [];

    public IReadOnlyList<MapSpawnArea> SpawnAreas { get; set; } = [];

    public IReadOnlyList<Vector2> QuestPoints { get; set; } = [];

    public IReadOnlySet<MapLayer> Layers { get; set; } = new HashSet<MapLayer>(Enum.GetValues<MapLayer>());

    public Vector2 Centre { get; set; }

    public float Across { get; set; } = 192f;

    public Vector2 Size { get; set; } = new Vector2(160f, 160f);

    public float Scale
    {
        get => Size.X / Across;
        set => Across = Size.X / value;
    }

    public float FitScale => Math.Min(Size.X / mapSize.X, Size.Y / mapSize.Y);

    private Vector2 Middle => Size / 2f;

    private Vector2 HalfMeters => Middle / Scale;

    public Vector2 SubpixelOffset => (Centre * Scale).Round() - (Centre * Scale);

    private Vector2 Origin => (Centre * Scale).Round() - Middle;

    public Vector2 ToViewPoint(Vector2 mapPoint)
    {
        return (mapPoint * Scale) - Origin;
    }

    public Vector2 ToMapPoint(Vector2 viewPoint)
    {
        return (viewPoint + Origin) / Scale;
    }

    public IReadOnlyList<float> ListScales(float largest)
    {
        var scales = new List<float>();

        for (var scale = largest; scale >= FitScale * SmallestZoomStep; scale /= 2f)
        {
            scales.Insert(0, scale);
        }

        scales.Insert(0, Math.Min(FitScale, largest));

        return scales;
    }

    public void ClampCentre()
    {
        Centre = new Vector2(ClampAxis(Centre.X, HalfMeters.X, mapSize.X), ClampAxis(Centre.Y, HalfMeters.Y, mapSize.Y));
    }

    public bool Contains(Vector2 mapPoint)
    {
        return new Rect2(Vector2.Zero, mapSize).HasPoint(mapPoint);
    }

    public IReadOnlyList<MapImageArea> FindImagesOverOverview(float detailScale)
    {
        var areas = new List<MapImageArea>();

        if (FindOverview() is { } overview)
        {
            areas.Add(overview);
        }

        if (Scale >= detailScale)
        {
            areas.AddRange(FindImages());
        }

        return areas;
    }

    private MapImageArea? FindOverview()
    {
        if (!images.HasOverview)
        {
            return null;
        }

        var meters = ((mapSize + new Vector2I(MapImages.OverviewMetersPerPixel - 1, MapImages.OverviewMetersPerPixel - 1))
                      / MapImages.OverviewMetersPerPixel) * MapImages.OverviewMetersPerPixel;

        return new MapImageArea(images.OverviewPath, new Rect2(ToViewPoint(Vector2.Zero), (Vector2)meters * Scale));
    }

    public IReadOnlyList<MapImageArea> FindImages(float margin = 0f)
    {
        var half = HalfMeters + new Vector2(margin, margin);
        var first = ToPart(Centre - half);
        var last = ToPart(Centre + half);
        var areas = new List<MapImageArea>();

        for (var partY = first.Y; partY <= last.Y; partY++)
        {
            for (var partX = first.X; partX <= last.X; partX++)
            {
                var part = new Vector2I(partX, partY);

                if (images.Parts.Contains(part))
                {
                    areas.Add(new MapImageArea(images.PathOf(part), ToViewRect(part)));
                }
            }
        }

        return areas;
    }

    public IReadOnlyList<MapMarker> PlaceMarkers(MapPlayer player, IEnumerable<MapCharacter> characters,
        Vector2? walkTarget, float? cameraYaw = null)
    {
        _markers.Clear();
        _shownCharacters.Clear();
        _npcNames.Clear();

        foreach (var character in characters)
        {
            if (character.HasSceneEvent)
            {
                continue;
            }

            _shownCharacters.Add(character);

            if (character.State.ControlType == CharacterControlType.Npc)
            {
                _npcNames.Add(character.State.Name);
            }
        }

        foreach (var npc in Layers.Contains(MapLayer.FarNpcs) ? Npcs : [])
        {
            if (!_npcNames.Contains(npc.Name))
            {
                AddInView(new MapMarker(MapMarkerKind.GenericNpc,
                    ToViewPoint(new Vector2(npc.Position.X, npc.Position.Y)), Name: npc.Name));
            }
        }

        foreach (var character in _shownCharacters)
        {
            AddInView(ToMarker(player, character));
        }

        foreach (var questPoint in QuestPoints)
        {
            AddInView(new MapMarker(MapMarkerKind.Quest, ToViewPoint(questPoint)));
        }

        if (walkTarget is { } target)
        {
            AddInView(new MapMarker(MapMarkerKind.WalkTarget, ToViewPoint(target)));
        }

        if (cameraYaw is { } yaw)
        {
            _markers.Add(new MapMarker(MapMarkerKind.CameraCone, ToViewPoint(player.Position), Heading: yaw));
        }

        _markers.Add(new MapMarker(MapMarkerKind.Player, ToViewPoint(player.Position), Heading: player.Yaw));

        return _markers;
    }

    public MapMarker? FindNpcAt(Vector2 viewPoint)
    {
        for (var index = _markers.Count - 1; index >= 0; index--)
        {
            var marker = _markers[index];

            if (marker.Kind is MapMarkerKind.Npc or MapMarkerKind.GenericNpc
                && marker.Position.DistanceTo(viewPoint) <= NpcIconRadius)
            {
                return marker;
            }
        }

        return null;
    }

    public Vector2 FindClickTarget(Vector2 viewPoint)
    {
        for (var index = _markers.Count - 1; index >= 0; index--)
        {
            var marker = _markers[index];

            if (marker.Kind == MapMarkerKind.Quest && marker.Position.DistanceTo(viewPoint) <= QuestMarkerRadius)
            {
                return ToMapPoint(marker.Position);
            }
        }

        return ToMapPoint(viewPoint);
    }

    public IReadOnlyList<MapAreaLabel> PlaceAreaLabels()
    {
        _areaLabels.Clear();

        foreach (var label in Layers.Contains(MapLayer.AreaNames) ? AreaLabels : [])
        {
            var position = ToViewPoint(label.Position);

            if (new Rect2(Vector2.Zero, Size).Grow(AreaLabelMargin).HasPoint(position))
            {
                _areaLabels.Add(label with { Position = position });
            }
        }

        return _areaLabels;
    }

    public MapPlacedSpawnArea? FindSpawnArea(Vector2 viewPoint, int playerLevel)
    {
        var mapPoint = ToMapPoint(viewPoint);

        foreach (var spawnArea in ListShownSpawnAreas())
        {
            if (spawnArea.Area.HasPoint(mapPoint))
            {
                return Place(spawnArea, playerLevel);
            }
        }

        return null;
    }

    public IReadOnlyList<MapPlacedSpawnArea> PlaceSpawnAreas(int playerLevel)
    {
        var view = new Rect2(Vector2.Zero, Size);

        _spawnAreas.Clear();

        foreach (var spawnArea in ListShownSpawnAreas())
        {
            var placed = Place(spawnArea, playerLevel);

            if (view.Intersects(placed.Rect))
            {
                _spawnAreas.Add(placed);
            }
        }

        return _spawnAreas;
    }

    private IReadOnlyList<MapSpawnArea> ListShownSpawnAreas()
    {
        return Layers.Contains(MapLayer.MonsterAreas) ? SpawnAreas : [];
    }

    private MapPlacedSpawnArea Place(MapSpawnArea spawnArea, int playerLevel)
    {
        return new MapPlacedSpawnArea(new Rect2(ToViewPoint(spawnArea.Area.Position), spawnArea.Area.Size * Scale),
            Nameplate.SelectLevelColor(spawnArea.Monsters.Max(monster => monster.Level) - playerLevel),
            spawnArea.Monsters);
    }

    private MapMarker ToMarker(MapPlayer player, MapCharacter character)
    {
        var state = character.State;
        var position = ToViewPoint(character.Position);

        return state.ControlType switch
        {
            CharacterControlType.Npc => new MapMarker(MapMarkerKind.Npc, position,
                state.NpcType is >= 1 and <= RoleCount ? state.NpcType : DefaultRole, Name: state.Name),
            CharacterControlType.Player => new MapMarker(ToPlayerKind(player, state), position),
            CharacterControlType.PlayerPet => new MapMarker(MapMarkerKind.Pet, position),
            _ when state.IsResource => new MapMarker(MapMarkerKind.Resource, position),
            _ => new MapMarker(MapMarkerKind.Monster, position)
        };
    }

    private static MapMarkerKind ToPlayerKind(MapPlayer player, CharacterState state)
    {
        if (player.Side != NoSide)
        {
            return state.Side == player.Side ? MapMarkerKind.SameSide : MapMarkerKind.EnemySide;
        }

        if (player.TeamLeaderId != NoTeam)
        {
            return state.TeamLeaderId == player.TeamLeaderId ? MapMarkerKind.PartyMember : MapMarkerKind.OtherPlayer;
        }

        return PetTypeIds.Contains(state.TypeId) ? MapMarkerKind.Pet : MapMarkerKind.OtherPlayer;
    }

    private void AddInView(MapMarker marker)
    {
        var offset = (marker.Position - Middle).Abs();

        if (offset.X <= Middle.X - EdgeMargin && offset.Y <= Middle.Y - EdgeMargin)
        {
            _markers.Add(marker);
        }
    }

    private Rect2 ToViewRect(Vector2I part)
    {
        var start = part * MapImages.PartMeters;
        var end = new Vector2I(Math.Min(start.X + MapImages.PartMeters, mapSize.X),
            Math.Min(start.Y + MapImages.PartMeters, mapSize.Y));

        return new Rect2(ToViewPoint(start), (Vector2)(end - start) * Scale);
    }

    private static float ClampAxis(float centre, float halfMeters, int mapMeters)
    {
        return mapMeters <= 2f * halfMeters ? mapMeters / 2f : Math.Clamp(centre, halfMeters, mapMeters - halfMeters);
    }

    private static Vector2I ToPart(Vector2 mapPoint)
    {
        return new Vector2I((int)Math.Floor(mapPoint.X / MapImages.PartMeters),
            (int)Math.Floor(mapPoint.Y / MapImages.PartMeters));
    }
}
