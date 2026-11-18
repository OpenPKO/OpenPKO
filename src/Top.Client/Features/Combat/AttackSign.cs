using System.Threading;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Rendering;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Models.Gltf;
using Top.Client.Rendering.Textures;
using Top.Logging;

namespace Top.Client.Features.Combat;

public partial class AttackSign : Node3D
{
    private const string CrystalModelPath = "models/item/targeta.glb";

    private const string RingTexturePath = "textures/effect/range.png";

    private Character? _target;

    [Export] public float AnimationSpeed { get; set; } = 2f;

    [Export] public float MarkOffset { get; set; } = 0.6f;

    [Export] public Node3D Crystal { get; set; } = null!;

    [Export] public Decal Ring { get; set; } = null!;

    public override void _Ready()
    {
        SetProcess(false);
        Ring.CullMask = RenderLayers.DecalTargets;
    }

    public void Setup(ModelFactory modelFactory, TextureCache textures)
    {
        LoadCrystal(modelFactory);
        LoadRing(textures);
    }

    public void ShowOn(Character target, AttackSignRing ring)
    {
        _target = target;
        Ring.Modulate = ThemeDB.GetProjectTheme().GetColor(ring switch
        {
            AttackSignRing.Helpful => AttackSignStyle.HelpfulRingName,
            AttackSignRing.Resource => AttackSignStyle.ResourceRingName,
            _ => AttackSignStyle.HarmfulRingName
        }, AttackSignStyle.Type);

        Follow(target);
        Show();
        SetProcess(true);
    }

    public void Clear()
    {
        _target = null;

        Hide();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (_target is not { } target || !IsInstanceValid(target) || !target.IsInsideTree() || target.IsDead)
        {
            Clear();

            return;
        }

        Follow(target);
    }

    private void Follow(Character target)
    {
        GlobalPosition = target.GlobalPosition;
        Crystal.Position = Vector3.Up * (target.Entry.Size.Height + MarkOffset);
    }

    private async void LoadCrystal(ModelFactory modelFactory)
    {
        await modelFactory.Import(CrystalModelPath, ImportLevel.Needed, CancellationToken.None);

        if (!IsInsideTree())
        {
            return;
        }

        if (modelFactory.Instantiate(CrystalModelPath) is not { } model)
        {
            Log.Warning($"the attack sign model {CrystalModelPath} did not load");

            return;
        }

        if (model.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName) is { } player)
        {
            player.SpeedScale = AnimationSpeed;
        }

        Crystal.AddChild(model);
    }

    private async void LoadRing(TextureCache textures)
    {
        var texture = await textures.Read(RingTexturePath);

        if (!IsInsideTree())
        {
            return;
        }

        if (texture == null)
        {
            Log.Warning($"the attack sign texture {RingTexturePath} did not load");

            return;
        }

        Ring.TextureAlbedo = texture;
    }
}
