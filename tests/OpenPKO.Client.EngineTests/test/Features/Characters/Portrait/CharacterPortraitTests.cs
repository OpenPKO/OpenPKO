using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Portrait;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Characters.Portrait;

[TestSuite]
[RequireGodotRuntime]
public class CharacterPortraitTests
{
    private const string PortraitPath = "res://Features/Characters/Portrait/CharacterPortrait.tscn";

    private const int LanceTypeId = 1;

    private const int SerpentineSwordId = 4;

    private const int OneSocketWithFieryGemLevel1Forge = 1_011_000_000;

    private const string RedLightTexturePath = "textures/item/red.png";

    private const int LinkCount = 34;

    private const double SecondsLimit = 60;

    private const int SettledFrameCount = 30;

    [TestCase((int)EquipmentSlot.RightHand)]
    [TestCase((int)EquipmentSlot.LeftHand)]
    public async Task A_forge_of_a_held_weapon_shows_its_light_and_refine_effect_until_the_weapon_is_removed(int slot)
    {
        var portrait = await AddPortrait();
        var red = await TestContent.ServerContent.TextureCache.Read(RedLightTexturePath);

        portrait.ShowCharacter(LanceTypeId, CreateLook(slot, SerpentineSwordId));
        await WaitForFrames(SettledFrameCount);

        AssertThat(CountEffects(portrait)).IsEqual(0);

        portrait.ShowCharacter(LanceTypeId,
            CreateLook(slot, SerpentineSwordId, forgeParameter: OneSocketWithFieryGemLevel1Forge));
        await WaitFor(() => CountEffects(portrait) > 0 && FindLightTexture(portrait) == red);

        AssertThat(CountEffects(portrait)).IsGreater(0);
        AssertThat(FindLightTexture(portrait)).IsEqual(red);

        portrait.ShowCharacter(LanceTypeId, CreateLook(slot, itemId: 0));
        await WaitFor(() => CountEffects(portrait) == 0 && FindLightTexture(portrait) == null);

        AssertThat(CountEffects(portrait)).IsEqual(0);
        AssertThat(FindLightTexture(portrait)).IsNull();
    }

    [TestCase]
    public async Task A_glow_apparel_shows_its_effect_until_its_durability_ends()
    {
        const int slot = (int)EquipmentSlot.GlowApparel;
        var portrait = await AddPortrait();
        var glowId = await FindGlowApparelId();

        portrait.ShowCharacter(LanceTypeId, CreateLook(slot, glowId));
        await WaitFor(() => CountEffects(portrait) > 0);

        AssertThat(CountEffects(portrait)).IsGreater(0);

        portrait.ShowCharacter(LanceTypeId, CreateLook(slot, glowId, durability: 0));
        await WaitFor(() => CountEffects(portrait) == 0);

        AssertThat(CountEffects(portrait)).IsEqual(0);
    }

    [TestCase]
    public async Task An_item_effect_turns_with_the_character()
    {
        const int slot = (int)EquipmentSlot.RightHand;
        var portrait = await AddPortrait();

        portrait.ShowCharacter(LanceTypeId,
            CreateLook(slot, SerpentineSwordId, forgeParameter: OneSocketWithFieryGemLevel1Forge));
        await WaitFor(() => CountEffects(portrait) > 0
                            && portrait.Stage.FindChildren("*", nameof(MeshInstance3D), owned: false).Count > 0);
        await WaitForFrames(SettledFrameCount);

        var facingFront = FindEmitter(portrait);

        portrait.Yaw = 180f;
        await WaitForFrames(2);

        var facingBack = FindEmitter(portrait);

        AssertThat(facingFront.X * facingBack.X).IsLess(0f);
    }

    private static async Task<int> FindGlowApparelId()
    {
        var items = await TestContent.ServerContent.TableReader.ReadItems();

        return items.First(item => item.EquipSlots.Contains((int)EquipmentSlot.GlowApparel)
                                   && item.Effects.Any(effect => effect.Trigger == ItemEffectTrigger.Equipped
                                                                 && effect.CharacterIds is not { Length: > 0 })).Id;
    }

    private static Vector3 FindEmitter(CharacterPortrait portrait)
    {
        var manager = portrait.Stage.GetChildren().OfType<EffectRenderer>().Single().Manager;

        for (var id = 1; id <= manager.EffectCount; id++)
        {
            if (manager.TryGetEmitter(id, out var emitter))
            {
                return emitter.Origin;
            }
        }

        throw new InvalidOperationException("the portrait plays no effect");
    }

    private static int CountEffects(CharacterPortrait portrait)
    {
        return portrait.Stage.GetChildren().OfType<EffectRenderer>().Single().Manager.EffectCount;
    }

    private static Texture2D? FindLightTexture(CharacterPortrait portrait)
    {
        return portrait.Stage.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>()
            .Where(mesh => mesh.Visible && mesh.Mesh?.GetSurfaceCount() > 0)
            .Select(mesh => mesh.GetSurfaceOverrideMaterial(0) as ShaderMaterial)
            .FirstOrDefault(material => material != null)?.GetShaderParameter("base_map").As<Texture2D>();
    }

    private static CharacterLook CreateLook(int slot, int itemId, int forgeParameter = 0, int durability = 1)
    {
        var equipmentIds = new int[LinkCount];
        var durabilities = new int[LinkCount];
        var forgeParameters = new int[LinkCount];

        equipmentIds[slot] = itemId;
        durabilities[slot] = durability;
        forgeParameters[slot] = forgeParameter;

        return new CharacterLook(0, equipmentIds, durabilities: durabilities, forgeParameters: forgeParameters);
    }

    private static async Task<CharacterPortrait> AddPortrait()
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var portrait = AutoFree(GD.Load<PackedScene>(PortraitPath).Instantiate<CharacterPortrait>())!;

        portrait.HoldsItems = true;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(portrait);
        portrait.Setup(await tables.ReadCharacters(), content.ModelFactory, await tables.ReadRigs(),
            await tables.ReadItems());
        portrait.SetupItemEffects(content.TextureCache, content.EffectLibrary, tables,
            await tables.ReadRefineEffects(), await tables.ReadGems());

        return portrait;
    }

    private static async Task WaitFor(Func<bool> condition)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(SecondsLimit * Stopwatch.Frequency);

        while (!condition() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private static async Task WaitForFrames(int count)
    {
        var tree = (SceneTree)Engine.GetMainLoop();

        for (var frame = 0; frame < count; frame++)
        {
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
