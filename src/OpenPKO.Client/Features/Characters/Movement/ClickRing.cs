using Godot;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Contracts.Assets.Effects;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters.Movement;

public partial class ClickRing : MultiMeshInstance3D
{
    private const string TexturePath = "textures/effect/sel1.png";

    private const int CellsPerSide = 8;

    private const float GroundOffset = 0.01f;

    private readonly GroundSheetMesh _mesh = new();

    private double _age;

    [Export] public float Size { get; set; } = 2f;

    [Export] public int FrameCount { get; set; } = 4;

    [Export] public double FrameTime { get; set; } = 0.03;

    public override void _Ready()
    {
        CastShadow = ShadowCastingSetting.Off;
        Layers = RenderLayers.Effects;
        SetProcess(false);
    }

    public async void Setup(TextureCache textures)
    {
        var texture = await textures.Read(TexturePath);

        if (!IsInsideTree())
        {
            return;
        }

        if (texture == null)
        {
            Log.Warning($"the click ring texture {TexturePath} did not load");

            return;
        }

        var key = new DrawKey(nameof(ClickRing), TexturePath, BlendClass.Screen, Billboard: false,
            BaseMaterial3D.TextureFilterEnum.Linear);

        MaterialOverride = EffectMaterial.Create(key, texture);
        Multimesh = new MultiMesh
        {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
            UseColors = true,
            UseCustomData = true,
            Mesh = _mesh.Mesh,
            InstanceCount = 1
        };
        Multimesh.SetInstanceColor(0, Colors.White);
    }

    public void PlayAt(MapGrid grid, Vector2 center)
    {
        if (Multimesh == null)
        {
            return;
        }

        _mesh.Rebuild(center, Vector2.One * Size, Vector2.Right, Vector2I.One * CellsPerSide,
            point => grid.SurfaceHeightAt(point) + GroundOffset);
        Multimesh.SetInstanceTransform(0, Transform3D.Identity);

        _age = 0;
        SetFrame(0);
        Show();
        SetProcess(true);
    }

    public override void _Process(double delta)
    {
        _age += delta;

        var frame = (int)(_age / FrameTime);

        if (frame >= FrameCount)
        {
            Hide();
            SetProcess(false);

            return;
        }

        SetFrame(frame);
    }

    private void SetFrame(int frame)
    {
        var width = 1f / FrameCount;

        Multimesh.SetInstanceCustomData(0, new Color(frame * width, 0f, width, 1f));
    }
}
