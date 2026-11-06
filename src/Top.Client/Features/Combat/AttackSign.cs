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

    private Character? _monster;

    [Export] public float AnimationSpeed { get; set; } = 2f;

    [Export] public float NameplateClearance { get; set; } = 0.6f;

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

    public void ShowOn(Character monster, bool isHelpful)
    {
        _monster = monster;
        Ring.Modulate = ThemeDB.GetProjectTheme().GetColor(
            isHelpful ? AttackSignStyle.HelpfulRingName : AttackSignStyle.HarmfulRingName, AttackSignStyle.Type);

        Follow(monster);
        Show();
        SetProcess(true);
    }

    public void Clear()
    {
        _monster = null;

        Hide();
        SetProcess(false);
    }

    public override void _Process(double delta)
    {
        if (_monster is not { } monster || !IsInstanceValid(monster) || !monster.IsInsideTree() || monster.IsDead)
        {
            Clear();

            return;
        }

        Follow(monster);
    }

    private void Follow(Character monster)
    {
        GlobalPosition = monster.GlobalPosition;
        Crystal.Position = Vector3.Up * (monster.Entry.Size.Height + NameplateClearance);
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
