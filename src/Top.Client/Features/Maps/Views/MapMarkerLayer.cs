using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.Maps.Views;

public partial class MapMarkerLayer : Control
{
    private const int RoleTileSize = 128;

    private const int RolePadding = 16;

    private const int PaddedRoleTileSize = RoleTileSize + (2 * RolePadding);

    private const float RoleSize = 18f;

    private const float PaddedRoleSize = RoleSize * PaddedRoleTileSize / RoleTileSize;

    private const float OutlineWidth = 1.5f;

    private const float PartyMemberRadius = 4f;

    private const float SideRadius = 3.5f;

    private const float DotRadius = 3f;

    private const float PetRadius = 2.5f;

    private const float GenericNpcRadius = 6f;

    private const float GenericNpcRingWidth = 2f;

    private const float GenericNpcDotRadius = 2f;

    private const float WalkTargetRadius = 4.5f;

    private const float WalkTargetWidth = 1.5f;

    private const float WalkTargetDotRadius = 1.5f;

    private const float QuestHalfSize = 5f;

    private const float QuestCentreHalfSize = 1.5f;

    private const int ArcPoints = 32;

    private static readonly Vector2[] ArrowShape =
    [
        new Vector2(0f, -8f), new Vector2(7f, 8f), new Vector2(0f, 4.16f), new Vector2(-7f, 8f)
    ];

    private readonly List<MapMarker> _markers = [];

    private readonly Vector2[] _arrow = new Vector2[ArrowShape.Length];

    private readonly Vector2[] _diamond = new Vector2[4];

    private readonly Vector2[] _diamondEdge = new Vector2[5];

    private Vector2 _offset;

    private ImageTexture? _paddedRoleTiles;

    [Export] public Texture2D RoleTiles { get; set; } = null!;

    public Vector2 Offset
    {
        get => _offset;
        set
        {
            if (_offset != value)
            {
                _offset = value;
                QueueRedraw();
            }
        }
    }

    public void ShowMarkers(IReadOnlyList<MapMarker> markers)
    {
        _markers.Clear();
        _markers.AddRange(markers);

        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawSetTransform(_offset);

        foreach (var marker in _markers)
        {
            switch (marker.Kind)
            {
                case MapMarkerKind.Player:
                    DrawArrow(marker);
                    break;
                case MapMarkerKind.Npc:
                    DrawRole(marker);
                    break;
                case MapMarkerKind.GenericNpc:
                    DrawGenericNpc(marker.Position);
                    break;
                case MapMarkerKind.WalkTarget:
                    DrawWalkTarget(marker.Position);
                    break;
                case MapMarkerKind.Quest:
                    DrawQuest(marker.Position);
                    break;
                case MapMarkerKind.PartyMember:
                    DrawDot(marker.Position, PartyMemberRadius, MapMarkerStyle.PartyName, isRinged: true);
                    break;
                case MapMarkerKind.Pet:
                    DrawDot(marker.Position, PetRadius, MapMarkerStyle.PetName);
                    break;
                case MapMarkerKind.SameSide:
                    DrawDot(marker.Position, SideRadius, MapMarkerStyle.SameSideName);
                    break;
                case MapMarkerKind.EnemySide:
                    DrawDot(marker.Position, SideRadius, MapMarkerStyle.EnemySideName);
                    break;
                case MapMarkerKind.OtherPlayer:
                    DrawDot(marker.Position, DotRadius, MapMarkerStyle.OtherPlayerName);
                    break;
                case MapMarkerKind.Resource:
                    DrawDot(marker.Position, DotRadius, MapMarkerStyle.ResourceName);
                    break;
                default:
                    DrawDot(marker.Position, DotRadius, MapMarkerStyle.MonsterName);
                    break;
            }
        }
    }

    private void DrawArrow(MapMarker marker)
    {
        var rotation = Mathf.DegToRad(marker.Heading);

        for (var index = 0; index < ArrowShape.Length; index++)
        {
            _arrow[index] = marker.Position + ArrowShape[index].Rotated(rotation);
        }

        DrawColoredPolygon(_arrow, GetThemeColor(MapMarkerStyle.PlayerName));
    }

    private void DrawRole(MapMarker marker)
    {
        _paddedRoleTiles ??= PadRoleTiles();

        var region = new Rect2((marker.Role - 1) * PaddedRoleTileSize, 0f, PaddedRoleTileSize, PaddedRoleTileSize);

        DrawTextureRectRegion(_paddedRoleTiles, new Rect2(
            marker.Position - new Vector2(PaddedRoleSize / 2f, PaddedRoleSize / 2f), PaddedRoleSize, PaddedRoleSize),
            region);
    }

    private ImageTexture PadRoleTiles()
    {
        var source = RoleTiles.GetImage();

        source.ClearMipmaps();
        source.Convert(Image.Format.Rgba8);

        var count = source.GetWidth() / RoleTileSize;
        var padded = Image.CreateEmpty(count * PaddedRoleTileSize, PaddedRoleTileSize, false, Image.Format.Rgba8);

        for (var index = 0; index < count; index++)
        {
            padded.BlitRect(source, new Rect2I(index * RoleTileSize, 0, RoleTileSize, RoleTileSize),
                new Vector2I((index * PaddedRoleTileSize) + RolePadding, RolePadding));
        }

        padded.GenerateMipmaps();

        return ImageTexture.CreateFromImage(padded);
    }

    private void DrawDot(Vector2 position, float radius, StringName colorName, bool isRinged = false)
    {
        var outline = GetThemeColor(MapMarkerStyle.OutlineName);

        if (isRinged)
        {
            DrawCircle(position, radius + (2f * OutlineWidth), outline, antialiased: true);
            DrawCircle(position, radius + OutlineWidth, GetThemeColor(MapMarkerStyle.WalkTargetName),
                antialiased: true);
        }
        else
        {
            DrawCircle(position, radius + OutlineWidth, outline, antialiased: true);
        }

        DrawCircle(position, radius, GetThemeColor(colorName), antialiased: true);
    }

    private void DrawGenericNpc(Vector2 position)
    {
        DrawCircle(position, GenericNpcRadius, GetThemeColor(MapMarkerStyle.NpcRingName), antialiased: true);
        DrawCircle(position, GenericNpcRadius - GenericNpcRingWidth, GetThemeColor(MapMarkerStyle.NpcBackgroundName),
            antialiased: true);
        DrawCircle(position, GenericNpcDotRadius, GetThemeColor(MapMarkerStyle.NpcGenericName), antialiased: true);
    }

    private void DrawQuest(Vector2 position)
    {
        var outline = GetThemeColor(MapMarkerStyle.OutlineName);

        DrawDiamond(position, QuestHalfSize + OutlineWidth, outline);
        DrawDiamond(position, QuestHalfSize, GetThemeColor(MapMarkerStyle.QuestName));
        DrawDiamond(position, QuestCentreHalfSize, outline);
    }

    private void DrawDiamond(Vector2 position, float halfSize, Color color)
    {
        var cornerDistance = halfSize * Mathf.Sqrt2;

        _diamond[0] = position + new Vector2(0f, -cornerDistance);
        _diamond[1] = position + new Vector2(cornerDistance, 0f);
        _diamond[2] = position + new Vector2(0f, cornerDistance);
        _diamond[3] = position + new Vector2(-cornerDistance, 0f);

        DrawColoredPolygon(_diamond, color);

        _diamond.CopyTo(_diamondEdge, 0);
        _diamondEdge[^1] = _diamond[0];

        DrawPolyline(_diamondEdge, color, 1f, true);
    }

    private void DrawWalkTarget(Vector2 position)
    {
        var outline = GetThemeColor(MapMarkerStyle.OutlineName);
        var color = GetThemeColor(MapMarkerStyle.WalkTargetName);

        DrawArc(position, WalkTargetRadius, 0f, Mathf.Tau, ArcPoints, outline, WalkTargetWidth + 2f, true);
        DrawArc(position, WalkTargetRadius, 0f, Mathf.Tau, ArcPoints, color, WalkTargetWidth, true);
        DrawCircle(position, WalkTargetDotRadius + 1f, outline, antialiased: true);
        DrawCircle(position, WalkTargetDotRadius, color, antialiased: true);
    }
}
