using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterBodyTests
{
    private const string CapsuleName = "Capsule";

    private const int DefenseTurretTypeId = 350;

    private const int LanceTypeId = 1;

    private const int SwordItemId = 1;

    private const int RightHandSlot = 9;

    private const int SwordApparelSlot = 28;

    private const int SwordApparelItemId = 5001;

    private const uint GripDummyId = 0;

    private const uint BackHangDummyId = 3;

    private const uint BackDummyId = 21;

    private const int SwordItemType = 1;

    private const int HeldItemId = 999999;

    private const float PoseTolerance = 0.01f;

    private const string ScaledGripModel = "models/item/01040049.glb";

    private const double BodySecondsLimit = 60;

    private static readonly string GripDummy = Naming.Dummy(0);

    [TestCase]
    public async Task Character_with_no_body_stands_as_a_capsule_of_its_size_in_metres()
    {
        var content = TestContent.ServerContent;
        var entry = new CharacterEntry
        {
            Id = 9999, Name = "No Body", Size = new CharacterSize { Height = 2f, Radius = 0.4f },
        };

        var body = CharacterBody.Load(entry, null, content.ModelFactory, await content.TableReader.ReadRigs(),
            await content.TableReader.ReadItems());

        AutoFree(body.Root);
        await WaitForBody(body);
        var capsule = (CapsuleMesh)body.Root.GetNode<MeshInstance3D>(CapsuleName).Mesh;

        AssertThat(capsule.Height).IsEqual(2f);
        AssertThat(capsule.Radius).IsEqual(0.4f);
    }

    [TestCase]
    public async Task Tower_with_no_head_part_keeps_its_tube_in_the_tube_slot()
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        characters.TryGetById(DefenseTurretTypeId, out var turret);
        var paths = ((TowerBody)turret!.Body).PartPaths;
        var entry = new CharacterEntry
        {
            Id = turret.Id, Name = turret.Name,
            Body = new TowerBody
            {
                Kind = CharacterKind.Tower, RigId = turret.Body.RigId,
                PartPaths = new()
                {
                    [TowerSlot.Base] = paths[TowerSlot.Base], [TowerSlot.Tube] = paths[TowerSlot.Tube],
                },
            },
        };

        var body = CharacterBody.Load(entry, null, content.ModelFactory, await content.TableReader.ReadRigs(),
            await content.TableReader.ReadItems());

        AutoFree(body.Root);
        await WaitForBody(body);
        AssertThat(body.Root.GetChildCount()).OverrideFailureMessage(
            "the tube has no head to attach to, so the base and the tube both stand on the root").IsEqual(2);
    }

    [TestCase]
    public async Task Sword_goes_on_the_back_out_of_fight_and_back_to_the_hand_in_fight()
    {
        var (body, swordPath) = await LoadLance(new CharacterLook(0, HoldInRightHand(SwordItemId)));
        AutoFree(body.Root);

        body.SwitchStance(false);

        await AssertHeldAt(body, swordPath, BackDummyId, BackHangDummyId);

        body.SwitchStance(true);

        await AssertHeldAt(body, swordPath, RightHandSlot, GripDummyId);
    }

    [TestCase]
    public async Task Sword_taken_out_of_fight_goes_on_the_back()
    {
        var (body, swordPath) = await LoadLance(new CharacterLook(0, []));
        var isLookShown = false;
        AutoFree(body.Root);

        body.LookShown += () => isLookShown = true;
        body.SwitchStance(false);
        body.ChangeLook(new CharacterLook(0, HoldInRightHand(SwordItemId)));

        await WaitFor(() => isLookShown, "the new look");
        await AssertHeldAt(body, swordPath, BackDummyId, BackHangDummyId);
    }

    [TestCase]
    public async Task Highlighted_body_keeps_the_highlight_on_the_parts_of_a_new_look_until_it_is_cleared()
    {
        var (body, _) = await LoadLance(new CharacterLook(0, []));
        var isLookShown = false;
        AutoFree(body.Root);

        body.LookShown += () => isLookShown = true;
        body.SetHighlighted(true);
        body.ChangeLook(new CharacterLook(0, HoldInRightHand(SwordItemId)));

        await WaitFor(() => isLookShown, "the new look");
        AssertThat(FindHeldMeshes(body)).IsNotEmpty();
        AssertThat(body.ListMeshes().Where(mesh => ReadHighlight(mesh) == Vector3.Zero)).IsEmpty();

        body.SetHighlighted(false);

        AssertThat(body.ListMeshes().Where(mesh => ReadHighlight(mesh) != Vector3.Zero)).IsEmpty();
    }

    [TestCase]
    public async Task Sword_with_a_sword_apparel_shows_the_apparel_model_in_the_hand()
    {
        var equipmentIds = new int[SwordApparelSlot + 1];

        equipmentIds[RightHandSlot] = SwordItemId;
        equipmentIds[SwordApparelSlot] = SwordApparelItemId;

        var (body, _) = await LoadLance(new CharacterLook(0, equipmentIds));
        AutoFree(body.Root);

        body.SwitchStance(true);

        await AssertHeldAt(body, await FindLanceModelPath(SwordApparelItemId), RightHandSlot, GripDummyId);
        AssertThat(body.GetHeldItemId(new CharacterLook(0, equipmentIds), RightHandSlot))
            .IsEqual(SwordApparelItemId);
    }

    [TestCase]
    public async Task Held_item_hides_its_light_layer_until_the_hand_shows_a_light_texture()
    {
        var (body, _) = await LoadLance(new CharacterLook(0, HoldInRightHand(SwordItemId)));
        AutoFree(body.Root);
        var layer = FindHeldMeshes(body).Single(IsLightLayer);
        var texture = ImageTexture.CreateFromImage(Image.CreateEmpty(2, 2, false, Image.Format.Rgba8));

        AssertThat(layer.Visible).OverrideFailureMessage("an item with no refine hides its light layer").IsFalse();

        body.ShowItemLight(RightHandSlot, texture);

        var light = (ShaderMaterial)layer.GetSurfaceOverrideMaterial(0);

        AssertThat(layer.Visible).IsTrue();
        AssertThat(light.GetShaderParameter("base_map").As<Texture2D>()).IsEqual(texture);
        AssertThat(light.Shader.Code).Contains("TOP_SRGB_ADD").Contains("TOP_UV_ANIMATED").Contains("TOP_UV_SCROLL");
        AssertThat(light.GetShaderParameter("uv_scroll_start").AsSingle()).IsEqual((float)AnimationClock.Now);
        AssertThat(body.Root.FindChildren("*", nameof(AnimationPlayer), owned: false)
            .Cast<AnimationPlayer>().Where(player => player.HasAnimation("light_scroll"))).IsEmpty();

        body.ShowItemLight(RightHandSlot, null);

        AssertThat(layer.Visible).IsFalse();
    }

    private static Vector3 ReadHighlight(GeometryInstance3D mesh)
    {
        return mesh.GetInstanceShaderParameter("highlight").AsVector3();
    }

    private static bool IsLightLayer(MeshInstance3D mesh)
    {
        return mesh.Mesh.SurfaceGetMaterial(0).GetMeta(TopMaterialExtension.MaterialIndexMeta, -1).AsInt32() == 1;
    }

    private static int[] HoldInRightHand(int itemId)
    {
        var equipmentIds = new int[RightHandSlot + 1];

        equipmentIds[RightHandSlot] = itemId;

        return equipmentIds;
    }

    private static async Task<(CharacterBody Body, string SwordPath)> LoadLance(CharacterLook look)
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        characters.TryGetById(LanceTypeId, out var lance);

        var body = CharacterBody.Load(lance!, look, content.ModelFactory, await content.TableReader.ReadRigs(),
            await content.TableReader.ReadItems());

        await WaitForBody(body);

        return (body, await FindLanceModelPath(SwordItemId));
    }

    private static async Task<string> FindLanceModelPath(int itemId)
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        var items = await content.TableReader.ReadItems();
        characters.TryGetById(LanceTypeId, out var lance);
        items.TryGetById(itemId, out var item);

        return item!.ModelPaths[lance!.Body.RigId];
    }

    private static async Task AssertHeldAt(CharacterBody body, string modelPath, uint characterDummy, uint itemDummy)
    {
        var reference = await InstantiateImported(modelPath);
        var fromDummy = reference.GetNodeOrNull<Node3D>(Naming.Dummy(itemDummy))?.Transform.Inverse()
                        ?? Transform3D.Identity;
        var at = body.GetDummyTransform(characterDummy)!.Value;

        foreach (var mesh in FindHeldMeshes(body))
        {
            var expected = at * fromDummy
                              * MeasureRelative(reference.GetNode<Node3D>(FindHeld(body).GetPathTo(mesh)), reference);

            AssertThat(IsClose(Pose(body, mesh), expected)).OverrideFailureMessage(
                $"{mesh.Name} is posed at {Pose(body, mesh)}, {Naming.Dummy(characterDummy)} holds it at {expected}")
                .IsTrue();
        }
    }

    [TestCase]
    public async Task Held_item_with_a_scaled_grip_keeps_its_original_size()
    {
        var (body, _) = await LoadHolding(ScaledGripModel);
        var edge = await MeasureLongestEdge(body, ScaledGripModel);

        AssertThat(edge).OverrideFailureMessage($"the longest edge in m: {edge}").IsBetween(0.69f, 0.79f);
    }

    [TestCase]
    public async Task Held_item_with_a_grip_scale_of_one_keeps_the_inverse_of_its_grip()
    {
        var paths = (await TestContent.ServerContent.TableReader.ReadItems())
            .Where(item => item.TypeId == SwordItemType)
            .SelectMany(item => item.ModelPaths.Values)
            .Distinct();
        var itemGrip = await FindGripWithScaleOfOne(paths);

        AssertThat(itemGrip?.Path).IsNotNull();

        var (body, _) = await LoadHolding(itemGrip!.Path);
        var reference = await InstantiateImported(itemGrip.Path);
        var hand = body.GetDummyTransform(RightHandSlot)!.Value;

        foreach (var mesh in FindHeldMeshes(body))
        {
            var expected = hand * itemGrip.Grip.AffineInverse()
                                * MeasureRelative(reference.GetNode<Node3D>(FindHeld(body).GetPathTo(mesh)), reference);

            AssertThat(IsClose(Pose(body, mesh), expected)).OverrideFailureMessage(
                $"{mesh.Name} is posed at {Pose(body, mesh)}, the hand dummy holds it at {expected}").IsTrue();
        }
    }

    private static async Task<ItemGrip?> FindGripWithScaleOfOne(IEnumerable<string> paths)
    {
        foreach (var path in paths)
        {
            var model = await InstantiateImported(path);

            if (model.GetNodeOrNull<Node3D>(GripDummy)?.Transform is { } grip
                && grip.Basis.Scale.IsEqualApprox(Vector3.One))
            {
                return new ItemGrip(path, grip);
            }
        }

        return null;
    }

    private static async Task<Node3D> InstantiateImported(string path)
    {
        await TestContent.ServerContent.ModelFactory.Import(path, ImportLevel.Needed, default);

        return AutoFree(TestContent.ServerContent.ModelFactory.Instantiate(path)!)!;
    }

    private static async Task<(CharacterBody Body, ItemEntry Item)> LoadHolding(string modelPath)
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        characters.TryGetById(LanceTypeId, out var entry);

        var item = new ItemEntry
        {
            Id = HeldItemId, TypeId = SwordItemType, EquipSlots = [RightHandSlot],
            ModelPaths = new() { [entry!.Body.RigId] = modelPath },
        };
        var equipment = new int[RightHandSlot + 1];

        equipment[RightHandSlot] = HeldItemId;

        var body = CharacterBody.Load(entry, new CharacterLook(0, equipment), content.ModelFactory,
            await content.TableReader.ReadRigs(), new ItemTable([item]));

        AutoFree(body.Root);
        await WaitForBody(body);

        return (body, item);
    }

    private static async Task WaitForBody(CharacterBody body)
    {
        await WaitFor(() => body.IsShown, "the body");
    }

    private static async Task WaitFor(Func<bool> isShown, string subject)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var deadline = Stopwatch.GetTimestamp() + (long)(BodySecondsLimit * Stopwatch.Frequency);

        while (!isShown() && Stopwatch.GetTimestamp() < deadline)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }

        AssertThat(isShown()).OverrideFailureMessage($"{subject} did not show in {BodySecondsLimit} s").IsTrue();
    }

    private static Node3D FindHeld(CharacterBody body)
    {
        return body.Root.GetChildren().OfType<Node3D>().Single(child => child is not MeshInstance3D);
    }

    private static IEnumerable<MeshInstance3D> FindHeldMeshes(CharacterBody body)
    {
        return FindHeld(body).FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>();
    }

    private static Transform3D Pose(CharacterBody body, MeshInstance3D mesh)
    {
        return MeasureRelative(mesh, body.Root) * SkinningShader.PoseRigid(mesh, AnimationClock.Now);
    }

    private static Transform3D MeasureRelative(Node3D node, Node ancestor)
    {
        var relative = Transform3D.Identity;

        for (var current = node; current != null && current != ancestor; current = current.GetParentOrNull<Node3D>())
        {
            relative = current.Transform * relative;
        }

        return relative;
    }

    private static bool IsClose(Transform3D actual, Transform3D expected)
    {
        return actual.Origin.DistanceTo(expected.Origin) <= PoseTolerance
               && actual.Basis.Column0.DistanceTo(expected.Basis.Column0) <= PoseTolerance
               && actual.Basis.Column1.DistanceTo(expected.Basis.Column1) <= PoseTolerance
               && actual.Basis.Column2.DistanceTo(expected.Basis.Column2) <= PoseTolerance;
    }

    private static async Task<float> MeasureLongestEdge(CharacterBody body, string modelPath)
    {
        var reference = await InstantiateImported(modelPath);
        var held = FindHeld(body);
        var box = default(Aabb);
        var scale = Vector3.One;
        var first = true;

        foreach (var mesh in FindHeldMeshes(body))
        {
            var fromModel = MeasureRelative(reference.GetNode<Node3D>(held.GetPathTo(mesh)), reference);
            var part = fromModel * mesh.GetAabb();

            scale = (Pose(body, mesh) * fromModel.AffineInverse()).Basis.Scale;
            box = first ? part : box.Merge(part);
            first = false;
        }

        var size = box.Size * scale;

        return Mathf.Max(size.X, Mathf.Max(size.Y, size.Z));
    }

    private record ItemGrip(string Path, Transform3D Grip);
}
