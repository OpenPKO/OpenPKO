using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Features.Characters;
using Top.Contracts.Tables.Characters;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterBodyTests
{
    private const string CapsuleName = "Capsule";

    [TestCase]
    public async Task Character_with_no_body_stands_as_a_capsule()
    {
        var content = TestContent.ServerContent;
        var entry = new CharacterEntry { Id = 9999, Name = "No Body", Height = 2f, Radius = 40 };

        var body = CharacterBody.Load(entry, null, content.ModelFactory, await content.TableReader.ReadRigs(),
            await content.TableReader.ReadItems());

        AutoFree(body.Root);
        AssertThat(body.Root.GetNodeOrNull<MeshInstance3D>(CapsuleName)).IsNotNull();
    }
}
