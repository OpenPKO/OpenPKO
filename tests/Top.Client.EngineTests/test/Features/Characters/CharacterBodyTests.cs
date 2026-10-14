using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Characters;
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
}
