using System.Threading;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Combat;

public partial class AttackSign : Node3D
{
    private const string CrystalModelPath = "models/item/targeta.glb";

    private Character? _target;

    [Export] public float AnimationSpeed { get; set; } = 2f;

    [Export] public float MarkOffset { get; set; } = 0.6f;

    [Export] public float RingDiameter { get; set; } = 1.2f;

    [Export] public Node3D Crystal { get; set; } = null!;

    [Export] public GroundRing Ring { get; set; } = null!;

    public override void _Ready()
    {
        SetProcess(false);
    }

    public void Setup(ModelFactory modelFactory)
    {
        LoadCrystal(modelFactory);
    }

    public void ShowOn(Character target, AttackSignRing ring)
    {
        _target = target;
        Ring.Color = ThemeDB.GetProjectTheme().GetColor(ring switch
        {
            AttackSignRing.Helpful => AttackSignStyle.HelpfulRingName,
            AttackSignRing.Resource => AttackSignStyle.ResourceRingName,
            _ => AttackSignStyle.HarmfulRingName
        }, AttackSignStyle.Type);

        Follow(target);
        Show();
        Ring.Show();
        SetProcess(true);
    }

    public void Clear()
    {
        _target = null;

        Hide();
        Ring.Hide();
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
        Ring.PlaceUnder(target, RingDiameter);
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
}
