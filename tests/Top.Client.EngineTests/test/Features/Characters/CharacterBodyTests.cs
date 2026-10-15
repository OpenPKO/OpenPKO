using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Characters;
using Top.Client.Messages.Play.Data;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Characters.Bodies;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterBodyTests
{
    private const string CapsuleName = "Capsule";

    private const int DefenseTurretTypeId = 350;

    private const int LanceTypeId = 1;

    private const int SwordItemId = 1;

    private const int RightHandSlot = 9;

    private const string RightHandDummyName = "dummy_9";

    private const string BackDummyName = "dummy_21";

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
        AssertThat(body.Root.GetChildCount()).OverrideFailureMessage(
            "the tube has no head to attach to, so the base and the tube both stand on the root").IsEqual(2);
    }

    [TestCase]
    public async Task Sword_goes_on_the_back_out_of_fight_and_back_to_the_hand_in_fight()
    {
        var body = await LoadLance(new CharacterLook(0, HoldInRightHand(SwordItemId)));
        AutoFree(body.Root);
        var hand = body.Root.FindChild(RightHandDummyName, recursive: true, owned: false);
        var back = body.Root.FindChild(BackDummyName, recursive: true, owned: false);

        body.SwitchStance(false);

        AssertThat(hand.GetChildCount()).IsEqual(0);
        AssertThat(back.GetChildCount()).IsEqual(1);

        body.SwitchStance(true);

        AssertThat(hand.GetChildCount()).IsEqual(1);
        AssertThat(back.GetChildCount()).IsEqual(0);
    }

    [TestCase]
    public async Task Sword_taken_out_of_fight_goes_on_the_back()
    {
        var body = await LoadLance(new CharacterLook(0, []));
        AutoFree(body.Root);

        body.SwitchStance(false);
        body.ChangeLook(new CharacterLook(0, HoldInRightHand(SwordItemId)));

        AssertThat(body.Root.FindChild(RightHandDummyName, recursive: true, owned: false).GetChildCount()).IsEqual(0);
        AssertThat(body.Root.FindChild(BackDummyName, recursive: true, owned: false).GetChildCount()).IsEqual(1);
    }

    private static int[] HoldInRightHand(int itemId)
    {
        var equipmentIds = new int[RightHandSlot + 1];

        equipmentIds[RightHandSlot] = itemId;

        return equipmentIds;
    }

    private static async Task<CharacterBody> LoadLance(CharacterLook look)
    {
        var content = TestContent.ServerContent;
        var characters = await content.TableReader.ReadCharacters();
        characters.TryGetById(LanceTypeId, out var lance);

        return CharacterBody.Load(lance!, look, content.ModelFactory, await content.TableReader.ReadRigs(),
            await content.TableReader.ReadItems());
    }
}
