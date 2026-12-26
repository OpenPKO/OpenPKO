using System;
using System.Collections.Generic;
using Godot;

namespace OpenPKO.Client.Features.Maps.Views;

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

    private const float DotCellSize = 12f;

    private const int DotCellPixels = 96;

    private const float DotPixelsPerUnit = DotCellPixels / DotCellSize;

    private static readonly Vector2[] ArrowShape =
    [
        new Vector2(0f, -6f), new Vector2(5f, 6f), new Vector2(0f, 3.12f), new Vector2(-5f, 6f)
    ];

    private static readonly DotStyle[] DotStyles =
    [
        new DotStyle(MapMarkerKind.Monster, [
            new DotLayer(DotRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(DotRadius, MapMarkerStyle.MonsterName)
        ]),
        new DotStyle(MapMarkerKind.PartyMember, [
            new DotLayer(PartyMemberRadius + (2f * OutlineWidth), MapMarkerStyle.OutlineName),
            new DotLayer(PartyMemberRadius + OutlineWidth, MapMarkerStyle.WalkTargetName),
            new DotLayer(PartyMemberRadius, MapMarkerStyle.PartyName)
        ]),
        new DotStyle(MapMarkerKind.Pet, [
            new DotLayer(PetRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(PetRadius, MapMarkerStyle.PetName)
        ]),
        new DotStyle(MapMarkerKind.SameSide, [
            new DotLayer(SideRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(SideRadius, MapMarkerStyle.SameSideName)
        ]),
        new DotStyle(MapMarkerKind.EnemySide, [
            new DotLayer(SideRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(SideRadius, MapMarkerStyle.EnemySideName)
        ]),
        new DotStyle(MapMarkerKind.OtherPlayer, [
            new DotLayer(DotRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(DotRadius, MapMarkerStyle.OtherPlayerName)
        ]),
        new DotStyle(MapMarkerKind.Resource, [
            new DotLayer(DotRadius + OutlineWidth, MapMarkerStyle.OutlineName),
            new DotLayer(DotRadius, MapMarkerStyle.ResourceName)
        ]),
        new DotStyle(MapMarkerKind.GenericNpc, [
            new DotLayer(GenericNpcRadius, MapMarkerStyle.NpcRingName),
            new DotLayer(GenericNpcRadius - GenericNpcRingWidth, MapMarkerStyle.NpcBackgroundName),
            new DotLayer(GenericNpcDotRadius, MapMarkerStyle.NpcGenericName)
        ])
    ];

    private static readonly int[] DotCells = ListDotCells();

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

    private ImageTexture? _dots;

    private Color _outlineColor;

    private Color _playerColor;

    private Color _cameraConeColor;

    private Color _walkTargetColor;

    private Color _questColor;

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

    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged)
        {
            _dots = null;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_dots == null)
        {
            ReadThemeColors();
            _dots = MakeDots();
        }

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
                case MapMarkerKind.WalkTarget:
                    DrawWalkTarget(marker.Position);
                    break;
                case MapMarkerKind.Quest:
                    DrawQuest(marker.Position);
                    break;
                default:
                    DrawDot(marker);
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

        DrawPolyline(_arrowEdge, _outlineColor, 2f * OutlineWidth, true);
        DrawColoredPolygon(_arrow, _playerColor);
        DrawPolyline(_arrowEdge, _playerColor, 1f, true);
    }

    private void DrawCameraCone(MapMarker marker)
    {
        var rotation = Mathf.DegToRad(marker.Heading);
        var halfAngle = Mathf.DegToRad(CameraConeHalfAngle);
        var color = _cameraConeColor;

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

    private void DrawDot(MapMarker marker)
    {
        var cell = DotCells[(int)marker.Kind];

        DrawTextureRectRegion(_dots, new Rect2(
                marker.Position - new Vector2(DotCellSize / 2f, DotCellSize / 2f), DotCellSize, DotCellSize),
            new Rect2(cell * DotCellPixels, 0f, DotCellPixels, DotCellPixels));
    }

    private void ReadThemeColors()
    {
        _outlineColor = GetThemeColor(MapMarkerStyle.OutlineName);
        _playerColor = GetThemeColor(MapMarkerStyle.PlayerName);
        _cameraConeColor = GetThemeColor(MapMarkerStyle.CameraConeName);
        _walkTargetColor = GetThemeColor(MapMarkerStyle.WalkTargetName);
        _questColor = GetThemeColor(MapMarkerStyle.QuestName);
    }

    private ImageTexture MakeDots()
    {
        var pixels = new byte[DotStyles.Length * DotCellPixels * DotCellPixels * 4];
        var rowPixels = DotStyles.Length * DotCellPixels;

        for (var cell = 0; cell < DotStyles.Length; cell++)
        {
            var layers = DotStyles[cell].Layers;
            var colors = Array.ConvertAll(layers, layer => GetThemeColor(layer.ColorName));

            for (var y = 0; y < DotCellPixels; y++)
            {
                for (var x = 0; x < DotCellPixels; x++)
                {
                    var distance = new Vector2(x + 0.5f - (DotCellPixels / 2f), y + 0.5f - (DotCellPixels / 2f))
                        .Length() / DotPixelsPerUnit;
                    var color = colors[0] with { A = 0f };

                    for (var index = 0; index < layers.Length; index++)
                    {
                        var coverage = Mathf.Clamp(((layers[index].Radius - distance) * DotPixelsPerUnit) + 0.5f, 0f,
                            1f);

                        color = Blend(color, colors[index], coverage * colors[index].A);
                    }

                    var offset = (((y * rowPixels) + (cell * DotCellPixels) + x) * 4);

                    pixels[offset] = (byte)color.R8;
                    pixels[offset + 1] = (byte)color.G8;
                    pixels[offset + 2] = (byte)color.B8;
                    pixels[offset + 3] = (byte)color.A8;
                }
            }
        }

        var image = Image.CreateFromData(rowPixels, DotCellPixels, false, Image.Format.Rgba8, pixels);

        image.GenerateMipmaps();

        return ImageTexture.CreateFromImage(image);
    }

    private static Color Blend(Color below, Color above, float alpha)
    {
        var resultAlpha = alpha + (below.A * (1f - alpha));

        if (resultAlpha <= 0f)
        {
            return below;
        }

        var belowWeight = below.A * (1f - alpha) / resultAlpha;
        var aboveWeight = alpha / resultAlpha;

        return new Color((above.R * aboveWeight) + (below.R * belowWeight),
            (above.G * aboveWeight) + (below.G * belowWeight), (above.B * aboveWeight) + (below.B * belowWeight),
            resultAlpha);
    }

    private static int[] ListDotCells()
    {
        var cells = new int[Enum.GetValues<MapMarkerKind>().Length];

        for (var cell = 0; cell < DotStyles.Length; cell++)
        {
            cells[(int)DotStyles[cell].Kind] = cell;
        }

        return cells;
    }

    private void DrawQuest(Vector2 position)
    {
        DrawDiamond(position, QuestHalfSize + OutlineWidth, _outlineColor);
        DrawDiamond(position, QuestHalfSize, _questColor);
        DrawDiamond(position, QuestCentreHalfSize, _outlineColor);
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
        DrawArc(position, WalkTargetRadius, 0f, Mathf.Tau, ArcPoints, _outlineColor, WalkTargetWidth + 2f, true);
        DrawArc(position, WalkTargetRadius, 0f, Mathf.Tau, ArcPoints, _walkTargetColor, WalkTargetWidth, true);
        DrawCircle(position, WalkTargetDotRadius + 1f, _outlineColor, antialiased: true);
        DrawCircle(position, WalkTargetDotRadius, _walkTargetColor, antialiased: true);
    }

    private record DotLayer(float Radius, StringName ColorName);

    private record DotStyle(MapMarkerKind Kind, DotLayer[] Layers);
}
