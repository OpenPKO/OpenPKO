using Godot;
using Godot.Collections;
using Top.Client.Features.Maps;
using Top.Client.Rendering;
using Top.Client.Rendering.Effects;
using Top.Client.Rendering.Textures;
using Top.Contracts.Assets.Effects;
using Top.Logging;

namespace Top.Client.Features.Characters.Movement;

public partial class ClickRing : MultiMeshInstance3D
{
    private const string TexturePath = "textures/effect/sel1.png";

    private const int CellsPerSide = 8;

    private const int VerticesPerSide = CellsPerSide + 1;

    private const float GroundOffset = 0.01f;

    private readonly ArrayMesh _mesh = new ArrayMesh();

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
            Mesh = _mesh,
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

        using var ground = BuildGround(grid, center);

        _mesh.ClearSurfaces();
        _mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, ground);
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

    private Array BuildGround(MapGrid grid, Vector2 center)
    {
        var vertices = new Vector3[VerticesPerSide * VerticesPerSide];
        var uvs = new Vector2[vertices.Length];
        var indices = new int[CellsPerSide * CellsPerSide * 6];
        var corner = center - (Vector2.One * Size / 2f);

        for (var row = 0; row < VerticesPerSide; row++)
        {
            for (var column = 0; column < VerticesPerSide; column++)
            {
                var uv = new Vector2(column, row) / CellsPerSide;
                var point = corner + (uv * Size);
                var height = Mathf.Max(grid.HeightAt(point.X, point.Y), grid.GroundHeightAt(point.X, point.Y));

                vertices[(row * VerticesPerSide) + column] = MapSpace.ToWorld(point.X, point.Y, height + GroundOffset);
                uvs[(row * VerticesPerSide) + column] = uv;
            }
        }

        var index = 0;

        for (var row = 0; row < CellsPerSide; row++)
        {
            for (var column = 0; column < CellsPerSide; column++)
            {
                var topLeft = (row * VerticesPerSide) + column;
                var bottomLeft = topLeft + VerticesPerSide;

                indices[index++] = topLeft;
                indices[index++] = topLeft + 1;
                indices[index++] = bottomLeft;
                indices[index++] = topLeft + 1;
                indices[index++] = bottomLeft + 1;
                indices[index++] = bottomLeft;
            }
        }

        var arrays = new Array();

        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uvs;
        arrays[(int)Mesh.ArrayType.Index] = indices;

        return arrays;
    }
}
