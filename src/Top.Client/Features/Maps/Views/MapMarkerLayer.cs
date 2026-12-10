using System.Collections.Generic;
using Godot;

namespace Top.Client.Features.Maps.Views;

public partial class MapMarkerLayer : Control
{
    private const int RoleTileSize = 128;

    private const int RolePadding = 12;

    private const int PaddedRoleTileSize = RoleTileSize + (2 * RolePadding);

    private const float RoleSize = 12f;

    private const float PaddedRoleSize = RoleSize * PaddedRoleTileSize / RoleTileSize;

    private const float OutlineWidth = 1f;

    private const float PartyMemberRadius = 2.5f;

    private const float SideRadius = 3f;

    private const float DotRadius = 2.5f;

    private const float PetRadius = 2.5f;

    private const float GenericNpcRadius = 4.5f;

    private const float GenericNpcRingWidth = 1f;

    private const float GenericNpcDotRadius = 1.5f;

    private const float WalkTargetRadius = 2.5f;

    private const float WalkTargetWidth = 1f;

    private const float WalkTargetDotRadius = 1f;

    private const float QuestHalfSize = 4f;

    private const float QuestCentreHalfSize = 1f;

    private const int ArcPoints = 32;

    private const float CameraConeLength = 56f;

    private const float CameraConeSolidLength = 32f;

    private const float CameraConeHalfAngle = 35f;

    private const int CameraConeArcPoints = 16;

    private static readonly Vector2[] ArrowShape =
    [
        new Vector2(0f, -6f), new Vector2(5f, 6f), new Vector2(0f, 3.12f), new Vector2(-5f, 6f)
    ];

    private readonly List<MapMarker> _markers = [];

    private readonly Vector2[] _arrow = new Vector2[ArrowShape.Length];

    private readonly Vector2[] _arrowEdge = new Vector2[ArrowShape.Length + 1];

    private readonly Vector2[] _diamond = new Vector2[4];

    private readonly Vector2[] _diamondEdge = new Vector2[5];

    private readonly Vector2[] _cameraCone = new Vector2[CameraConeArcPoints + 1];

    private readonly Vector2[] _cameraConeOuterArc = new Vector2[CameraConeArcPoints];

    private readonly Vector2[] _cameraConeFade = new Vector2[4];

    private readonly Color[] _cameraConeFadeColors = new Color[4];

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

    public void SetMarkers(IReadOnlyList<MapMarker> markers)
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
                case MapMarkerKind.CameraCone:
                    DrawCameraCone(marker);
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

        _arrow.CopyTo(_arrowEdge, 0);
        _arrowEdge[^1] = _arrow[0];

        DrawPolyline(_arrowEdge, GetThemeColor(MapMarkerStyle.OutlineName), 2f * OutlineWidth, true);
        var color = GetThemeColor(MapMarkerStyle.PlayerName);

        DrawColoredPolygon(_arrow, color);
        DrawPolyline(_arrowEdge, color, 1f, true);
    }

    private void DrawCameraCone(MapMarker marker)
    {
        var rotation = Mathf.DegToRad(marker.Heading);
        var halfAngle = Mathf.DegToRad(CameraConeHalfAngle);
        var color = GetThemeColor(MapMarkerStyle.CameraConeName);

        _cameraCone[0] = marker.Position;

        for (var index = 0; index < CameraConeArcPoints; index++)
        {
            var angle = rotation + Mathf.Lerp(-halfAngle, halfAngle, index / (CameraConeArcPoints - 1f));

            _cameraCone[index + 1] = marker.Position + new Vector2(0f, -CameraConeSolidLength).Rotated(angle);
            _cameraConeOuterArc[index] = marker.Position + new Vector2(0f, -CameraConeLength).Rotated(angle);
        }

        DrawColoredPolygon(_cameraCone, color);

        _cameraConeFadeColors[0] = color;
        _cameraConeFadeColors[1] = color;
        _cameraConeFadeColors[2] = color with { A = 0f };
        _cameraConeFadeColors[3] = color with { A = 0f };

        for (var index = 1; index < CameraConeArcPoints; index++)
        {
            _cameraConeFade[0] = _cameraCone[index];
            _cameraConeFade[1] = _cameraCone[index + 1];
            _cameraConeFade[2] = _cameraConeOuterArc[index];
            _cameraConeFade[3] = _cameraConeOuterArc[index - 1];

            DrawPolygon(_cameraConeFade, _cameraConeFadeColors);
        }
    }

    private void DrawRole(MapMarker marker)
    {
        _paddedRoleTiles ??= PadRoleTiles();

        var region = new Rect2((marker.Role - 1) * PaddedRoleTileSize, 0f, PaddedRoleTileSize, PaddedRoleTileSize);

        DrawTextureRectRegion(_paddedRoleTiles, new Rect2(
                marker.Position - new Vector2(PaddedRoleSize / 2f, PaddedRoleSize / 2f), PaddedRoleSize,
                PaddedRoleSize),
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
