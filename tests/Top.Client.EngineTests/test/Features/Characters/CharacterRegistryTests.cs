using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.UI.Localization;
using Top.Client.Core;
using Top.Client.Features.Characters;
using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models.Gltf;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.Features.Characters;

[TestSuite]
[RequireGodotRuntime]
public class CharacterRegistryTests
{
    private const int LanceTypeId = 1;

    private const int WeirdMonsterTypeId = 6;

    private const int Ship01TypeId = 301;

    private const int ArgentMapId = 1;

    private const string ClipLibraryName = "clips";

    private const string IdleAnimation = "clips/04_waiting2";

    private const string BodyIdleAnimation = "01_waiting";

    private const int FinishWaitInClipLengths = 2;

    private Node3D _characterRoot = null!;

    [BeforeTest]
    public void AddCharacterRoot()
    {
        _characterRoot = AutoFree(new Node3D())!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(_characterRoot);
    }

    [TestCase]
    public async Task Added_character_in_a_fight_zone_loops_its_fight_idle_by_replay()
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(LanceTypeId);

        var character = registry.Add(state, state);

        var player = character.GetNode("Body").GetNode<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName);

        AssertThat(player.CurrentAnimation).IsEqual(IdleAnimation);
        AssertThat(player.GetAnimation(IdleAnimation).LoopMode).IsEqual(Animation.LoopModeEnum.None);

        var clipLength = player.GetAnimation(IdleAnimation).Length;
        var finishTimeout = TimeSpan.FromSeconds(clipLength * FinishWaitInClipLengths);

        await AssertSignal(player).IsEmitted(AnimationMixer.SignalName.AnimationFinished, new StringName(IdleAnimation))
            .WithTimeout((int)finishTimeout.TotalMilliseconds);

        AssertThat(player.IsPlaying()).IsTrue();
        AssertThat(player.CurrentAnimation).IsEqual(IdleAnimation);
        AssertThat(player.CurrentAnimationPosition).IsLess(clipLength);
    }

    [TestCase(LanceTypeId, IdleAnimation)]
    [TestCase(WeirdMonsterTypeId, BodyIdleAnimation)]
    [TestCase(Ship01TypeId, BodyIdleAnimation)]
    public async Task Added_character_in_a_fight_zone_plays_its_idle_clip_through_its_rig(int typeId, string idleAnimation)
    {
        var registry = await CreateRegistry();
        var state = CreatePlayerState(typeId);

        var character = registry.Add(state, state);

        var drivingPlayers = character.GetNode("Body").FindChildren("*", nameof(AnimationPlayer), owned: false)
            .Cast<AnimationPlayer>()
            .Where(player => player.HasAnimationLibrary(ClipLibraryName))
            .ToArray();

        AssertThat(drivingPlayers.Length).IsEqual(1);
        AssertThat(drivingPlayers[0].CurrentAnimation.ToString()).IsEqual(idleAnimation);
    }

    [TestCase]
    public async Task Remove_all_takes_every_character_out_of_the_registry_and_the_scene()
    {
        var registry = await CreateRegistry();
        var player = CreatePlayerState(LanceTypeId);
        var monster = CreatePlayerState(WeirdMonsterTypeId) with
        {
            WorldId = 2, ControlType = CharacterControlType.Monster
        };

        registry.Add(player, player);
        registry.Add(monster, player);

        registry.RemoveAll();

        AssertThat(registry.Characters.Any()).IsFalse();
        AssertThat(registry.Find(monster.WorldId)).IsNull();
        AssertThat(_characterRoot.GetChildren().OfType<Character>().Any()).IsFalse();
    }

    private static CharacterState CreatePlayerState(int typeId)
    {
        return new CharacterState(1, CharacterControlType.Player, typeId, "Tester", System.Numerics.Vector2.Zero, 0,
            0, 0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 100, 100, 0, 0, 0, 0, 0, 4.8f, null, null);
    }

    private static ActiveTheme StartNavy()
    {
        var activeTheme = new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders);

        activeTheme.Start(ThemeLibrary.NavyId);

        return activeTheme;
    }

    private async Task<CharacterRegistry> CreateRegistry()
    {
        var content = TestContent.ServerContent;
        var tables = content.TableReader;
        var source = content.ContentRoot.Source;
        var mapEntry = new MapLookup(await tables.ReadMaps(), source).FindById(ArgentMapId);
        var camera = AutoFree(new Camera3D())!;

        _characterRoot.AddChild(camera);

        return new CharacterRegistry(_characterRoot, GD.Load<PackedScene>("res://Features/Characters/Nameplate.tscn"), camera,
            new InputGate(), StartNavy(), await tables.ReadCharacters(), content.ModelFactory, await tables.ReadRigs(),
            await tables.ReadItems(), await tables.ReadShips(),
            await tables.ReadShipParts(), await new MapReader(source).Read(mapEntry.MapPath), new Localizer("en"));
    }
}
