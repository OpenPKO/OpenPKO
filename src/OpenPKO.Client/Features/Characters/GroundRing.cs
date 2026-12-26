using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering;
using OpenPKO.Contracts.Tables.Characters;

namespace OpenPKO.Client.Features.Characters;

public partial class GroundRing : MeshInstance3D
{
    private const int SegmentCount = 48;

    private readonly GroundLineMesh _mesh = new();

    private readonly StandardMaterial3D _material = new()
    {
        RenderPriority = 1,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
    };

    private MapGrid? _grid;

    private RingShape? _shape;

    [Export] public float LineWidth { get; set; } = 0.05f;

    [Export] public float GroundOffset { get; set; } = 0.05f;

    public Color Color
    {
        get => _material.AlbedoColor;
        set => _material.AlbedoColor = value;
    }

    public override void _Ready()
    {
        Mesh = _mesh.Mesh;
        MaterialOverride = _material;
        CastShadow = ShadowCastingSetting.Off;
        Layers = RenderLayers.Effects;
        Hide();
    }

    public void Setup(MapGrid grid)
    {
        _grid = grid;
        _shape = null;
    }

    public void PlaceUnder(Character target, float diameter)
    {
        var shape = new RingShape(target.Motion.MapPosition, diameter,
            target.Entry.Movement.Terrain == MovementTerrain.Sea);

        if (_grid is not { } grid || shape == _shape)
        {
            return;
        }

        _shape = shape;

        _mesh.AddCircle(shape.Center, (diameter - LineWidth) / 2f, LineWidth, SegmentCount,
            point => (shape.IsOnSea ? MapGrid.SeaLevel : grid.SurfaceHeightAt(point)) + GroundOffset);
        _mesh.Rebuild();
    }

    private record RingShape(Vector2 Center, float Diameter, bool IsOnSea);
}
