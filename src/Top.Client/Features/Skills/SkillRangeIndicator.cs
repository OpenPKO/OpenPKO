using System.Collections.Generic;
using Godot;
using Godot.Collections;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Combat;
using Top.Client.Features.Maps;
using Top.Client.Rendering;
using Top.Contracts.Tables.Skills;

namespace Top.Client.Features.Skills;

public partial class SkillRangeIndicator : Node3D
{
    private const int StopSegmentCount = 24;

    private const int MinimumEdgeSegmentCount = 16;

    private readonly ArrayMesh _edgeMesh = new ArrayMesh();

    private readonly ArrayMesh _walkLineMesh = new ArrayMesh();

    private MapGrid? _grid;

    private PredictedMotion? _predictedMotion;

    private EdgeShape? _edgeShape;

    private WalkLineShape? _walkLineShape;

    [Export] public MeshInstance3D Edge { get; set; } = null!;

    [Export] public MeshInstance3D WalkLine { get; set; } = null!;

    [Export] public Decal Fill { get; set; } = null!;

    [Export] public bool HidesInRange { get; set; }

    [Export] public float EdgeWidth { get; set; } = 0.08f;

    [Export] public float LineWidth { get; set; } = 0.1f;

    [Export] public float DashLength { get; set; } = 0.2f;

    [Export] public float DashGap { get; set; } = 0.25f;

    [Export] public float StopRadius { get; set; } = 0.6f;

    [Export] public float SegmentLength { get; set; } = 0.5f;

    [Export] public float GroundOffset { get; set; } = 0.05f;

    [Export] public float FillHeight { get; set; } = 6f;

    public override void _Ready()
    {
        Edge.Mesh = _edgeMesh;
        WalkLine.Mesh = _walkLineMesh;
        Fill.CullMask = RenderLayers.DecalTargets;
    }

    public void Setup(MapGrid grid, PredictedMotion predictedMotion)
    {
        _grid = grid;
        _predictedMotion = predictedMotion;

        Clear();
    }

    public void Place(SkillEntry skill, Character? target, Vector2? groundPoint)
    {
        if (_grid is not { } grid || _predictedMotion is not { Character: var caster } predictedMotion)
        {
            return;
        }

        var center = caster.Motion.MapPosition;
        var range = AttackRange.Measure(caster.Entry.Size.Radius, skill.Target.Distance);
        var aimRange = AttackRange.Measure(caster.Entry.Size.Radius, skill.Target.Distance,
            target?.Entry.Size.Radius ?? 0f);
        var aimPoint = target?.Motion.MapPosition ?? groundPoint;
        var isOutOfRange = aimPoint is { } point && center.DistanceTo(point) > aimRange;

        Visible = !HidesInRange || isOutOfRange;
        WalkLine.Visible = isOutOfRange;

        if (!Visible)
        {
            return;
        }

        PlaceEdge(grid, new EdgeShape(center, range));

        if (isOutOfRange)
        {
            PlaceWalkLine(grid, predictedMotion, new WalkLineShape(center, aimPoint!.Value, aimRange));
        }
    }

    public void Clear()
    {
        _edgeShape = null;
        _walkLineShape = null;

        Hide();
    }

    private void PlaceEdge(MapGrid grid, EdgeShape shape)
    {
        if (shape == _edgeShape)
        {
            return;
        }

        _edgeShape = shape;

        var theme = ThemeDB.GetProjectTheme();
        var vertices = new List<Vector3>();
        var segmentCount = Mathf.Max(MinimumEdgeSegmentCount,
            Mathf.CeilToInt(Mathf.Tau * shape.Range / SegmentLength));

        AddCircle(grid, vertices, shape.Center, shape.Range - (EdgeWidth / 2f), EdgeWidth, segmentCount);
        Rebuild(_edgeMesh, vertices);

        ((StandardMaterial3D)Edge.MaterialOverride).AlbedoColor =
            theme.GetColor(SkillRangeIndicatorStyle.EdgeName, SkillRangeIndicatorStyle.Type);
        Fill.Modulate = theme.GetColor(SkillRangeIndicatorStyle.FillName, SkillRangeIndicatorStyle.Type);
        Fill.Position = MapSpace.ToWorld(shape.Center.X, shape.Center.Y, MeasureHeight(grid, shape.Center));
        Fill.Size = new Vector3(shape.Range * 2f, FillHeight, shape.Range * 2f);
    }

    private void PlaceWalkLine(MapGrid grid, PredictedMotion predictedMotion, WalkLineShape shape)
    {
        if (shape == _walkLineShape)
        {
            return;
        }

        _walkLineShape = shape;

        var path = predictedMotion.FindAttackPath(shape.Target, shape.Range);
        var vertices = new List<Vector3>();

        AddDashes(grid, vertices, path);
        AddCircle(grid, vertices, path[^1], StopRadius, LineWidth, StopSegmentCount);
        Rebuild(_walkLineMesh, vertices);

        ((StandardMaterial3D)WalkLine.MaterialOverride).AlbedoColor =
            ThemeDB.GetProjectTheme().GetColor(SkillRangeIndicatorStyle.WalkLineName, SkillRangeIndicatorStyle.Type);
    }

    private void AddDashes(MapGrid grid, List<Vector3> vertices, Vector2[] path)
    {
        var start = 0f;

        for (var index = 1; index < path.Length; index++)
        {
            var from = path[index - 1];
            var length = from.DistanceTo(path[index]);
            var direction = (path[index] - from).Normalized();

            for (; start < length; start += DashLength + DashGap)
            {
                AddSegment(grid, vertices, from + (direction * start),
                    from + (direction * Mathf.Min(start + DashLength, length)), LineWidth);
            }

            start -= length;
        }
    }

    private void AddCircle(MapGrid grid, List<Vector3> vertices, Vector2 center, float radius, float width,
        int segmentCount)
    {
        for (var index = 0; index < segmentCount; index++)
        {
            AddSegment(grid, vertices, center + (Vector2.Right.Rotated(Mathf.Tau * index / segmentCount) * radius),
                center + (Vector2.Right.Rotated(Mathf.Tau * (index + 1) / segmentCount) * radius), width);
        }
    }

    private void AddSegment(MapGrid grid, List<Vector3> vertices, Vector2 from, Vector2 to, float width)
    {
        var side = (to - from).Orthogonal().Normalized() * (width / 2f);
        var fromLeft = ToGround(grid, from + side);
        var fromRight = ToGround(grid, from - side);
        var toLeft = ToGround(grid, to + side);
        var toRight = ToGround(grid, to - side);

        vertices.AddRange([fromLeft, toLeft, fromRight, fromRight, toLeft, toRight]);
    }

    private Vector3 ToGround(MapGrid grid, Vector2 point)
    {
        return MapSpace.ToWorld(point.X, point.Y, MeasureHeight(grid, point) + GroundOffset);
    }

    private static float MeasureHeight(MapGrid grid, Vector2 point)
    {
        return Mathf.Max(grid.HeightAt(point.X, point.Y), grid.GroundHeightAt(point.X, point.Y));
    }

    private static void Rebuild(ArrayMesh mesh, List<Vector3> vertices)
    {
        mesh.ClearSurfaces();

        if (vertices.Count == 0)
        {
            return;
        }

        using var arrays = new Array();

        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices.ToArray();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
    }

    private record EdgeShape(Vector2 Center, float Range);

    private record WalkLineShape(Vector2 Start, Vector2 Target, float Range);
}
