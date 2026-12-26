using System.Threading;
using Godot;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Models.Gltf;
using Top.Logging;

namespace Top.Client.Features.Characters.Movement;

public partial class MoveTargetMarker : Node3D
{
    private const string ModelPath = "models/item/target.glb";

    [Export] public float AnimationSpeed { get; set; } = 2f;

    public bool HidesWhenWalkEnds { get; private set; }

    public async void Setup(ModelFactory modelFactory)
    {
        await modelFactory.Import(ModelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInsideTree())
        {
            return;
        }

        if (modelFactory.Instantiate(ModelPath) is not { } model)
        {
            Log.Warning($"the move target model {ModelPath} did not load");

            return;
        }

        if (model.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName) is { } player)
        {
            player.SpeedScale = AnimationSpeed;
        }

        AddChild(model);
    }

    public void ShowAt(Vector3 position, bool hidesWhenWalkEnds)
    {
        Position = position;
        HidesWhenWalkEnds = hidesWhenWalkEnds;
        Show();
    }
}
