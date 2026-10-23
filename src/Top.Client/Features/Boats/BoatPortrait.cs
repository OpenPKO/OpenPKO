using Godot;
using Top.Client.Features.Characters;
using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using Top.Logging;

namespace Top.Client.Features.Boats;

public partial class BoatPortrait : SubViewportContainer
{
    private const int WaitingAction = 1;

    private const float FacingYaw = 180f;

    private const float ViewAngle = 50f;

    private const float ViewPitch = 24f;

    private const float FieldOfView = 30f;

    private const float SunkOpacity = 0.5f;

    private static readonly Vector3 DefaultSunDirection = MapSpace.ToWorld(1f, 1f, -1f);

    private static readonly StringName SaturationParameter = "saturation";

    private static readonly StringName IsRoundParameter = "is_round";

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private CharacterBody? _body;

    private int? _typeId;

    private ShipLook? _look;

    [Export] public Camera3D Camera { get; set; } = null!;

    [Export] public DirectionalLight3D Light { get; set; } = null!;

    [Export] public Node3D Stage { get; set; } = null!;

    [Export] public bool IsRound { get; set; } = true;

    public override void _Ready()
    {
        Light.Basis = Basis.LookingAt(DefaultSunDirection);
        Camera.Fov = FieldOfView;

        ((ShaderMaterial)Material).SetShaderParameter(IsRoundParameter, IsRound);
    }

    public void Setup(CharacterTable characterTable, ModelFactory modelFactory, RigTable rigTable,
        ShipTable shipTable, ShipPartTable shipPartTable)
    {
        _characterTable = characterTable;
        _modelFactory = modelFactory;
        _rigTable = rigTable;
        _shipTable = shipTable;
        _shipPartTable = shipPartTable;
    }

    public void ShowBoat(int typeId, ShipLook look)
    {
        if (typeId == _typeId && IsShowing(look))
        {
            return;
        }

        RemoveBody();

        _typeId = typeId;
        _look = look;

        if (!_characterTable.TryGetById(typeId, out var entry))
        {
            Log.Warning($"the character table has no row {typeId}, the boat portrait shows no boat");

            return;
        }

        var body = CharacterBody.LoadParts(entry, ShipParts.Select(look, _shipTable, _shipPartTable), _modelFactory,
            _rigTable);

        body.Root.Rotation = new Vector3(0f, MapSpace.ToWorldYaw(FacingYaw), 0f);
        body.Shown += () => PlaceCamera(body);

        Stage.AddChild(body.Root);

        body.PlayAction(WaitingAction, PlayMode.Loop);

        _body = body;
    }

    public void SetSunk(bool isSunk)
    {
        ((ShaderMaterial)Material).SetShaderParameter(SaturationParameter, isSunk ? 0f : 1f);

        Modulate = Modulate with { A = isSunk ? SunkOpacity : 1f };
    }

    private static Aabb MeasureBounds(Node node, Transform3D toStage, Aabb bounds, ref bool hasBounds)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D child3D)
            {
                continue;
            }

            var transform = toStage * child3D.Transform;

            if (child is VisualInstance3D visual && visual.Visible)
            {
                var childBounds = transform * visual.GetAabb();

                bounds = hasBounds ? bounds.Merge(childBounds) : childBounds;
                hasBounds = true;
            }

            bounds = MeasureBounds(child, transform, bounds, ref hasBounds);
        }

        return bounds;
    }

    private bool IsShowing(ShipLook look)
    {
        return _look != null && _look.ShipId == look.ShipId && _look.BowId == look.BowId
               && _look.EngineId == look.EngineId;
    }

    private void PlaceCamera(CharacterBody body)
    {
        if (body != _body)
        {
            return;
        }

        var hasBounds = false;
        var bounds = MeasureBounds(body.Root, body.Root.Transform, new Aabb(), ref hasBounds);

        if (!hasBounds)
        {
            return;
        }

        var centre = bounds.GetCenter();
        var radius = bounds.Size.Length() / 2f;
        var distance = radius / Mathf.Sin(Mathf.DegToRad(FieldOfView) / 2f);
        var angle = Mathf.DegToRad(ViewAngle);
        var pitch = Mathf.DegToRad(ViewPitch);
        var direction = MapSpace.ToWorld(-Mathf.Sin(angle) * Mathf.Cos(pitch), Mathf.Cos(angle) * Mathf.Cos(pitch),
            Mathf.Sin(pitch));

        Camera.Transform = new Transform3D(Basis.LookingAt(-direction), centre + (direction * distance));
    }

    private void RemoveBody()
    {
        if (_body == null)
        {
            return;
        }

        Stage.RemoveChild(_body.Root);
        _body.Root.QueueFree();

        _body = null;
    }
}
