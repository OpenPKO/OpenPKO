using System.Threading;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.SceneEvents;

public partial class SceneEventMarker : Node3D
{
    private PlayGroup? _bornEffect;

    [Export] public Label3D NameLabel { get; set; } = null!;

    [Export] public Node3D Body { get; set; } = null!;

    [Export] public float AnimationSpeed { get; set; } = 2f;

    public void Setup(Vector3 groundPoint, float bodyYaw, string name)
    {
        Position = groundPoint;
        Body.Position = new Vector3(0f, Mathf.Max(MapGrid.SeaLevel - groundPoint.Y, 0f), 0f);
        Body.Rotation = new Vector3(0f, bodyYaw, 0f);
        NameLabel.Text = name;
        NameLabel.Visible = name.Length > 0;
    }

    public async void PlayBornEffect(int effectId, EffectRenderer effectRenderer)
    {
        var bornEffect = new PlayGroup(effectRenderer.Manager);

        _bornEffect = bornEffect;

        if (await effectRenderer.Start(effectId, new Transform3D(Basis.Identity, Position), loops: true) is { } id)
        {
            bornEffect.Add(id);
        }
    }

    public async void LoadModel(string modelPath, ModelFactory modelFactory)
    {
        await modelFactory.Import(modelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInstanceValid(this) || !IsInsideTree())
        {
            return;
        }

        if (modelFactory.Instantiate(modelPath) is not { } model)
        {
            Log.Warning($"the scene event model {modelPath} did not load");

            return;
        }

        if (model.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName) is { } player)
        {
            player.SpeedScale = AnimationSpeed;
        }

        Body.AddChild(model);
    }

    public override void _ExitTree()
    {
        _bornEffect?.Close();
    }
}
