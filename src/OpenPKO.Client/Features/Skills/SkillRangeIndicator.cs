using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering;
using OpenPKO.Contracts.Tables.Skills;

namespace OpenPKO.Client.Features.Skills;

public partial class SkillRangeIndicator : Node3D
{
    private const int StopSegmentCount = 24;

    private const int MinimumEdgeSegmentCount = 16;

    private readonly GroundLineMesh _edgeMesh = new();

    private readonly GroundLineMesh _walkLineMesh = new();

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
        Edge.Mesh = _edgeMesh.Mesh;
        WalkLine.Mesh = _walkLineMesh.Mesh;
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
        var segmentCount = Mathf.Max(MinimumEdgeSegmentCount,
            Mathf.CeilToInt(Mathf.Tau * shape.Range / SegmentLength));

        _edgeMesh.AddCircle(shape.Center, shape.Range - (EdgeWidth / 2f), EdgeWidth, segmentCount,
            point => MeasureLineHeight(grid, point));
        _edgeMesh.Rebuild();

        ((StandardMaterial3D)Edge.MaterialOverride).AlbedoColor =
            theme.GetColor(SkillRangeIndicatorStyle.EdgeName, SkillRangeIndicatorStyle.Type);
        Fill.Modulate = theme.GetColor(SkillRangeIndicatorStyle.FillName, SkillRangeIndicatorStyle.Type);
        Fill.Position = MapSpace.ToWorld(shape.Center.X, shape.Center.Y, grid.SurfaceHeightAt(shape.Center));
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

        AddDashes(grid, path);
        _walkLineMesh.AddCircle(path[^1], StopRadius, LineWidth, StopSegmentCount,
            point => MeasureLineHeight(grid, point));
        _walkLineMesh.Rebuild();

        ((StandardMaterial3D)WalkLine.MaterialOverride).AlbedoColor =
            ThemeDB.GetProjectTheme().GetColor(SkillRangeIndicatorStyle.WalkLineName, SkillRangeIndicatorStyle.Type);
    }

    private void AddDashes(MapGrid grid, Vector2[] path)
    {
        var start = 0f;

        for (var index = 1; index < path.Length; index++)
        {
            var from = path[index - 1];
            var length = from.DistanceTo(path[index]);
            var direction = (path[index] - from).Normalized();

            for (; start < length; start += DashLength + DashGap)
            {
                _walkLineMesh.AddLine(from + (direction * start),
                    from + (direction * Mathf.Min(start + DashLength, length)), LineWidth,
                    point => MeasureLineHeight(grid, point));
            }

            start -= length;
        }
    }

    private float MeasureLineHeight(MapGrid grid, Vector2 point)
    {
        return grid.SurfaceHeightAt(point) + GroundOffset;
    }

    private record EdgeShape(Vector2 Center, float Range);

    private record WalkLineShape(Vector2 Start, Vector2 Target, float Range);
}
