using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.Lobby.Select.Widgets;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Lobby.Select;

[TestSuite]
[RequireGodotRuntime]
public class CharacterStandTests
{
    private const int LanceTypeId = 1;

    private const int RightHandSlot = 9;

    private const int SwordItemType = 1;

    private const int AnimatedItemId = 999999;

    private const string AnimatedModel = "models/scene/cc-bd044.glb";

    private const string AmbientTint = "ambient_tint";

    private const string UvOffset = "uv_offset";

    private const string BoneFrames = "bone_frames";

    private const string MaterialPlayerPattern = "MaterialAnimationPlayer*";

    private const double AnimationSeconds = 0.1;

    private const double BodySecondsLimit = 60;

    private const int UnknownTypeId = 999999;

    private const int LinkCount = 34;

    private const int SettledFrameCount = 30;

    private Node3D _root = null!;

    private EffectRenderer _effectRenderer = null!;

    [BeforeTest]
    public void AddRoot()
    {
        _root = AutoFree(new Node3D())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_root);

        var content = TestContent.ServerContent;

        _effectRenderer = new EffectRenderer();
        _effectRenderer.Setup(content.TextureCache, content.ModelFactory, content.EffectLibrary, content.TableReader);
        _root.AddChild(_effectRenderer);
    }

    [TestCase]
    public async Task Selecting_a_stand_changes_the_tint_of_that_stand_only()
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        var rigs = await content.TableReader.ReadRigs();
        var items = await content.TableReader.ReadItems();
        var slot = new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, []));
        var selected = CreateStand();
        var other = CreateStand();

        await ShowCharacter(selected, slot);
        await ShowCharacter(other, slot);
        characters.TryGetById(LanceTypeId, out var entry);

        var worldBody = CharacterBody.Load(entry, null, content.ModelFactory, rigs, items);
        var world = AutoFree(worldBody.Root)!;

        _root.AddChild(world);

        await WaitForBodies(selected, other);
        await WaitForBody(worldBody);

        var selectedBefore = ReadTints(selected);
        var otherBefore = ReadTints(other);
        var worldBefore = ReadTints(world);

        selected.Select(1);

        var selectedAfter = ReadTints(selected);

        AssertThat(selectedBefore).IsNotEmpty();
        AssertThat(selectedAfter).OverrideFailureMessage("the selected stand shows its tint").IsNotEqual(selectedBefore);
        AssertThat(selectedAfter.All(tint => tint == Vector3.One)).IsTrue();
        AssertThat(ReadTints(other)).OverrideFailureMessage("another stand keeps its tint").IsEqual(otherBefore);
        AssertThat(ReadTints(world)).OverrideFailureMessage("a world character keeps its tint").IsEqual(worldBefore);
    }

    [TestCase]
    public async Task Stand_shows_its_name_tag_at_once_and_its_body_when_ready()
    {
        var content = TestContent.ServerContent;
        var stand = CreateStand();

        await ShowCharacter(stand, new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, [])),
            modelFactory: new ModelFactory(content.ContentRoot.Folder));

        AssertThat(stand.Nameplate.Visible).IsTrue();
        AssertThat(HasVisibleBody(stand)).IsFalse();

        await WaitForBodies(stand);

        AssertThat(ReadBodyMeshes(stand)).IsNotEmpty();
        AssertThat(ReadBodyMeshes(stand).All(mesh => mesh.IsVisibleInTree())).IsTrue();
    }

    [TestCase]
    public async Task Stand_shows_a_baked_body()
    {
        var stand = CreateStand();

        await ShowCharacter(stand, new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, [])));

        await WaitForBodies(stand);

        var meshes = stand.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh != stand.Placeholder)
            .ToList();

        AssertThat(stand.FindChildren("*", nameof(Skeleton3D), owned: false)).IsEmpty();
        AssertThat(meshes).IsNotEmpty();
        AssertThat(ReadParameters(meshes, BoneFrames).All(frames => frames.As<Texture2D>() != null)).IsTrue();
    }

    [TestCase]
    public async Task Stand_body_keeps_the_geometry_of_the_model()
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        var rigs = await content.TableReader.ReadRigs();
        var items = await content.TableReader.ReadItems();
        var stand = CreateStand();

        await ShowCharacter(stand, new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, [])));
        characters.TryGetById(LanceTypeId, out var entry);

        var worldBody = CharacterBody.Load(entry, null, content.ModelFactory, rigs, items);
        var world = AutoFree(worldBody.Root)!;

        _root.AddChild(world);

        await WaitForBodies(stand);
        await WaitForBody(worldBody);

        var bodyGeometry = ReadGeometry(stand, stand.Placeholder);

        AssertThat(bodyGeometry).IsNotEmpty();
        AssertThat(bodyGeometry).IsEqual(ReadGeometry(world));
    }

    [TestCase]
    public async Task Held_item_on_a_stand_still_plays_its_material_animation()
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        characters.TryGetById(LanceTypeId, out var entry);

        var item = new ItemEntry
        {
            Id = AnimatedItemId, TypeId = SwordItemType, EquipSlots = [RightHandSlot],
            ModelPaths = new() { [entry.Body.RigId] = AnimatedModel },
        };
        var equipment = new int[RightHandSlot + 1];

        equipment[RightHandSlot] = AnimatedItemId;

        var stand = CreateStand();

        await ShowCharacter(stand,
            new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, equipment)),
            new ItemTable([item]));

        await WaitForBodies(stand);

        var players = stand.FindChildren(MaterialPlayerPattern, nameof(AnimationPlayer), owned: false)
            .Cast<AnimationPlayer>()
            .ToList();
        var meshes = players[0].GetParent().FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .ToList();
        var before = ReadParameters(meshes, UvOffset);

        foreach (var player in players)
        {
            player.Advance(AnimationSeconds);
        }

        AssertThat(ReadParameters(meshes, UvOffset)).IsNotEqual(before);
    }

    [TestCase((int)EquipmentSlot.Wings)]
    [TestCase((int)EquipmentSlot.Cloak)]
    public async Task Equipped_item_shows_its_effects_until_the_stand_is_cleared(int slot)
    {
        var stand = CreateStand();

        await ShowCharacter(stand, await CreateCharacterWithItemEffect(slot));
        await WaitFor(() => EffectCount > 0);

        AssertThat(EffectCount).IsGreater(0);

        stand.Clear();

        AssertThat(EffectCount).IsEqual(0);
    }

    [TestCase((int)EquipmentSlot.Fairy)]
    [TestCase((int)EquipmentSlot.RearFairy)]
    [TestCase((int)EquipmentSlot.GlowApparel)]
    public async Task Fairy_and_glow_apparel_show_no_effects(int slot)
    {
        var stand = CreateStand();

        await ShowCharacter(stand, await CreateCharacterWithItemEffect(slot));
        await WaitForBodies(stand);
        await WaitForFrames(SettledFrameCount);

        AssertThat(EffectCount).IsEqual(0);
    }

    [TestCase]
    public async Task Item_effects_end_when_the_stand_shows_another_character()
    {
        var stand = CreateStand();

        await ShowCharacter(stand, await CreateCharacterWithItemEffect((int)EquipmentSlot.Wings));
        await WaitFor(() => EffectCount > 0);

        AssertThat(EffectCount).IsGreater(0);

        await ShowCharacter(stand,
            new CharacterSlot("Other", "Pirate", 1, LanceTypeId, new CharacterLook(0, [])));
        await WaitForFrames(SettledFrameCount);

        AssertThat(EffectCount).IsEqual(0);
    }

    [TestCase]
    public async Task Item_effects_end_when_the_stand_leaves_the_tree()
    {
        var stand = CreateStand();

        await ShowCharacter(stand, await CreateCharacterWithItemEffect((int)EquipmentSlot.Wings));
        await WaitFor(() => EffectCount > 0);

        AssertThat(EffectCount).IsGreater(0);

        _root.RemoveChild(stand);
        stand.QueueFree();

        AssertThat(EffectCount).IsEqual(0);
    }

    [TestCase]
    public async Task Item_effects_do_not_start_after_the_stand_is_cleared()
    {
        var stand = CreateStand();

        await ShowCharacter(stand, await CreateCharacterWithItemEffect((int)EquipmentSlot.Wings));
        stand.Clear();
        await WaitForFrames(SettledFrameCount);

        AssertThat(EffectCount).IsEqual(0);
    }

    [TestCase]
    public async Task Placeholder_shows_no_item_effects()
    {
        var stand = CreateStand();
        var slot = await CreateCharacterWithItemEffect((int)EquipmentSlot.Wings);

        await ShowCharacter(stand, slot);
        await WaitFor(() => EffectCount > 0);

        AssertThat(EffectCount).IsGreater(0);

        await ShowCharacter(stand, new CharacterSlot(slot.Name, slot.Job, slot.Level, UnknownTypeId, slot.Look));
        await WaitForFrames(SettledFrameCount);

        AssertThat(stand.Placeholder.Visible).IsTrue();
        AssertThat(EffectCount).IsEqual(0);
    }

    private int EffectCount => _effectRenderer.Manager.EffectCount;

    private static async Task<CharacterSlot> CreateCharacterWithItemEffect(int equipmentSlot)
    {
        var itemSlot = equipmentSlot == (int)EquipmentSlot.RearFairy ? (int)EquipmentSlot.Fairy : equipmentSlot;
        var items = await TestContent.ServerContent.TableReader.ReadItems();
        var equipment = new int[LinkCount];

        equipment[equipmentSlot] = items.First(item => item.EquipSlots.Contains(itemSlot)
                                              && item.Effects.Any(IsShownOnLance)).Id;

        return new CharacterSlot("Tester", "Pirate", 1, LanceTypeId, new CharacterLook(0, equipment));
    }

    private static bool IsShownOnLance(ItemEffect effect)
    {
        return effect.Trigger == ItemEffectTrigger.Equipped
               && (effect.CharacterIds is not { Length: > 0 } characterIds || characterIds.Contains(LanceTypeId));
    }

    private async Task ShowCharacter(CharacterStand stand, CharacterSlot characterSlot, ItemTable? items = null,
        ModelFactory? modelFactory = null)
    {
        var content = TestContent.ServerContent;
        var tableReader = content.TableReader;

        stand.ShowCharacter(characterSlot, await tableReader.ReadCharacters(), modelFactory ?? content.ModelFactory,
            await tableReader.ReadRigs(), items ?? await tableReader.ReadItems(), await tableReader.ReadRefineEffects(),
            await tableReader.ReadGems(), content.TextureCache, _effectRenderer);
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!condition() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrame();
        }
    }

    private static async Task WaitForFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await WaitForFrame();
        }
    }

    private static List<MeshInstance3D> ReadBodyMeshes(CharacterStand stand)
    {
        return stand.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh != stand.Placeholder)
            .ToList();
    }

    private static bool HasVisibleBody(CharacterStand stand)
    {
        return ReadBodyMeshes(stand).Any(mesh => mesh.IsVisibleInTree());
    }

    private static async Task WaitForBodies(params CharacterStand[] stands)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!stands.All(HasVisibleBody) && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrame();
        }

        AssertThat(stands.All(HasVisibleBody)).OverrideFailureMessage(
            $"a stand body did not show in {BodySecondsLimit} s").IsTrue();
    }

    private static async Task WaitForBody(CharacterBody body)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!body.IsShown && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrame();
        }

        AssertThat(body.IsShown).OverrideFailureMessage($"the body did not show in {BodySecondsLimit} s").IsTrue();
    }

    private static async Task WaitForFrame()
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
    }

    private static Variant[] ReadParameters(IEnumerable<MeshInstance3D> meshes, string parameter)
    {
        return meshes
            .SelectMany(mesh => Enumerable.Range(0, mesh.Mesh.GetSurfaceCount()).Select(mesh.GetActiveMaterial))
            .OfType<ShaderMaterial>()
            .Select(material => material.GetShaderParameter(parameter))
            .ToArray();
    }

    private static string[] ReadGeometry(Node root, Node? excluded = null)
    {
        return root.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh != excluded && mesh.Mesh != null)
            .Select(mesh => $"{mesh.Name} {mesh.Mesh.GetSurfaceCount()} {mesh.Mesh.GetAabb()}")
            .ToArray();
    }

    private static Vector3?[] ReadTints(Node root)
    {
        return ReadParameters(root.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>(),
                AmbientTint)
            .Select(tint => tint.VariantType == Variant.Type.Nil ? (Vector3?)null : tint.AsVector3())
            .ToArray();
    }

    private CharacterStand CreateStand()
    {
        var nameplate = GD.Load<PackedScene>("res://Features/Lobby/Select/Widgets/StandNameplate.tscn")
            .Instantiate<StandNameplate>();
        var stand = GD.Load<PackedScene>("res://Features/Lobby/Select/CharacterStand.tscn")
            .Instantiate<CharacterStand>();

        nameplate.Setup(new Localizer("en"));
        stand.Nameplate = nameplate;
        stand.Ring = new Node3D();

        _root.AddChild(nameplate);
        _root.AddChild(stand.Ring);
        _root.AddChild(stand);

        return stand;
    }
}
