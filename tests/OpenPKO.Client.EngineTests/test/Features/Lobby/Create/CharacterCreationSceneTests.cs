using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Client.Features.Lobby.Create.Widgets;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Account.Events;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Lobby.Create;

[TestSuite]
[RequireGodotRuntime]
public class CharacterCreationSceneTests
{
    private const int SlotCap = 3;

    private const int LanceIndex = 0;

    private const int AmiIndex = 3;

    private const int ArgentCityIndex = 0;

    private const int ShaitanCityIndex = 1;

    private const int IcicleCityIndex = 2;

    private const double LoadSecondsLimit = 120;

    private const int SceneChangeFrames = 2;

    private const float BlockWidth = 600f;

    private const double PageChangeSeconds = 0.6;

    private const float PointedPoseStartSeconds = 500f / 30f;

    private static readonly StringName CancelAction = "ui_cancel";

    private SceneTree _tree = null!;

    private Node _runnerScene = null!;

    private FakeServerConnection _connection = null!;

    private Session _session = null!;

    private SceneRouter _router = null!;

    [BeforeTest]
    public void StartFromEmptyScene()
    {
        _tree = (SceneTree)Engine.GetMainLoop();
        _runnerScene = _tree.CurrentScene;

        var emptyScene = new Node();

        _tree.Root.AddChild(emptyScene);
        _tree.CurrentScene = emptyScene;

        _connection = new FakeServerConnection();
        _session = new Session
        {
            CurrentServer = new ServerEntry { Name = "Test", Host = "127.0.0.1", Port = ServerEntry.DefaultPort },
        };

        new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders).Start(ThemeLibrary.NavyId);

        var settings = new ClientSettings(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        var mainWindow = AutoFree(new MainWindow())!;
        mainWindow.Setup(settings, _tree.Root, isVsyncDisabledForRun: false, areFpsLimitsIgnored: false);
        _router = new SceneRouter(_tree, new ServerStore(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()),
            Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())),
            _session, _connection, TestContent.ServerContent, new WorldCursorService(new CursorSkin()),
            new Localizer("en"),
            settings, mainWindow,
            new ActiveTheme(ThemeLibrary.BuiltIn, StyleCatalog.Builders), TestAudioSystem.Shared, []);
    }

    [AfterTest]
    public async Task RestoreRunnerScene()
    {
        await WaitForFrames(SceneChangeFrames);

        if (_tree.CurrentScene != _runnerScene)
        {
            _tree.CurrentScene?.Free();
        }

        _tree.CurrentScene = _runnerScene;
    }

    [TestCase]
    public async Task Create_on_character_select_opens_creation_and_exit_goes_back()
    {
        _router.GoToCharacterSelect(CreatePayload());
        await WaitForFrames(SceneChangeFrames);

        var select = (CharacterSelectScene)_tree.CurrentScene;

        select.CharacterSelectScreen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(SceneChangeFrames);

        var creation = _tree.CurrentScene as CharacterCreationScene;

        AssertThat(creation).OverrideFailureMessage("CREATE did not open character creation").IsNotNull();
        var isIntroShownWithoutRows = creation!.Screen.Intro.Visible && creation.Screen.CharacterRows.GetChildCount() == 0;

        await WaitUntil(() =>
        {
            isIntroShownWithoutRows |= creation.Screen.Intro.Visible && creation.Screen.CharacterRows.GetChildCount() == 0;

            return creation.Screen.CharacterRows.GetChildCount() == StartingCharacterList.Characters.Count;
        });

        AssertThat(isIntroShownWithoutRows).OverrideFailureMessage("the intro showed before its character rows").IsFalse();
        AssertThat(creation.Screen.Intro.Visible).IsTrue();
        AssertThat(creation.Screen.CharacterRows.GetChildCount()).IsEqual(StartingCharacterList.Characters.Count);
        AssertThat(creation.Screen.CharacterDescriptionRows.All(row => row.ShowsModel && row.ModelStand.GetChildCount() == 1))
            .OverrideFailureMessage("a character row shows no model in its portrait").IsTrue();
        AssertThat(creation.Screen.CharacterDescriptionRows[0].TextLabel.Text).IsEqual(
            "Top notch pirate. Always in search of a sacred relic that will open up the way to the Gate of Heaven.");

        creation.Screen.IntroExitButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(SceneChangeFrames);

        AssertThat(_tree.CurrentScene is CharacterSelectScene).IsTrue();
    }

    [TestCase]
    public async Task Pointer_on_a_character_plays_its_second_pose_and_lights_it_and_a_click_opens_its_paths_in_that_pose()
    {
        var scene = await OpenPick();
        var character = FindCharacterPoint(scene, LanceIndex);

        PushMotion(character);
        await WaitForFrames(10);

        AssertThat(ReadLight(scene, LanceIndex)).IsGreater(1f);
        AssertThat(Enumerable.Range(1, StartingCharacterList.Characters.Count - 1).All(index => ReadLight(scene, index) == 1f))
            .IsTrue();
        AssertThat(ReadPosePosition(scene, "geom_1")).IsGreaterEqual(PointedPoseStartSeconds);

        PushClick(character);
        await WaitForFrames(2);

        AssertThat(scene.Screen.Flow.Step).IsEqual(CreationStep.Paths);
        AssertThat(scene.Screen.ChosenCharacterIndex).IsEqual(LanceIndex);
        AssertThat(scene.Screen.CharacterAreaLayer.Visible).IsFalse();
        AssertThat(ReadLight(scene, LanceIndex)).IsGreater(1f);
        AssertThat(ReadPosePosition(scene, "geom_1")).IsGreaterEqual(PointedPoseStartSeconds);
    }

    [TestCase]
    public async Task The_character_in_the_swim_ring_moves_its_bones_and_stays_at_the_ring()
    {
        var scene = await OpenPick();
        var skeleton = FindSkeleton(scene, AmiIndex);
        var ring = (Node3D)scene.WorldRoot.FindChild(
            OpenPKO.Contracts.Assets.Models.Naming.Dummy(StartingCharacterList.Characters[AmiIndex].ScenePart.CarrierDummyId!.Value),
            recursive: true, owned: false)!;
        var before = ReadBonePoses(skeleton);

        await WaitSeconds(0.5);

        var after = ReadBonePoses(skeleton);
        var movedBones = before.Zip(after).Count(pair => !pair.First.IsEqualApprox(pair.Second));

        AssertThat(movedBones).IsGreater(skeleton.GetBoneCount() / 2);
        AssertThat(skeleton.GetParentNode3D().GlobalPosition.DistanceTo(ring.GlobalPosition)).IsLess(0.01f);
    }

    [TestCase]
    public async Task The_title_of_the_paths_step_stays_in_place_while_the_page_changes()
    {
        var scene = await OpenPick();
        var titleTops = new List<float>();

        scene.Screen.PickCharacter(LanceIndex);

        var end = Stopwatch.GetTimestamp() + (long)(PageChangeSeconds * Stopwatch.Frequency);

        while (Stopwatch.GetTimestamp() < end)
        {
            await WaitForFrames(1);
            titleTops.Add(scene.Screen.BlockTitle.GlobalPosition.Y);
        }

        AssertThat(scene.Screen.BlockTitle.Text).IsEqual("Available classes for Lance");
        AssertThat(scene.Screen.Block.Size.X).IsEqualApprox(BlockWidth, 0.5f);
        AssertThat(titleTops.Max() - titleTops.Min()).IsLess(1f);
        AssertThat(scene.Screen.BlockTitle.GetGlobalRect().End.Y)
            .IsLessEqual(scene.Screen.ClassTree.GlobalPosition.Y);
    }

    [TestCase]
    public async Task Esc_goes_back_one_step()
    {
        var scene = await OpenPick();

        scene.Screen.PickCharacter(LanceIndex);
        scene.Screen.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        PushCancel();
        await WaitForFrames(1);
        AssertThat(scene.Screen.Flow.Step).IsEqual(CreationStep.Paths);

        PushCancel();
        await WaitForFrames(1);
        AssertThat(scene.Screen.Flow.Step).IsEqual(CreationStep.Pick);
    }

    [TestCase]
    public async Task A_short_name_shows_a_toast_and_an_empty_name_disables_choose_city()
    {
        var scene = await OpenLook();
        var screen = scene.Screen;

        AssertThat(screen.ChooseCityButton.Disabled).IsTrue();
        AssertThat(screen.Block.Subtitle.Text).StartsWith("A Mysterious Race - Lance. Top notch pirate wanted by the Navy.");

        TypeName(screen, "Ke");
        screen.ChooseCityButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Look);
        AssertThat(screen.Toast.Visible).IsTrue();
        AssertThat(screen.Toast.TextLabel.Text).IsEqual("At least 3 characters");
    }

    [TestCase]
    public async Task The_pointed_city_zooms_with_its_text_and_a_click_asks_to_start_there()
    {
        var scene = await OpenCity();
        var screen = scene.Screen;
        var areas = screen.CityMap.GetChildren().OfType<CityArea>().ToList();
        var shaitan = areas[ShaitanCityIndex];
        var point = shaitan.HitBox.GetGlobalRect().GetCenter();

        AssertThat(ZoomedCities(areas)).IsEmpty();
        AssertThat(screen.Block.Subtitle.Text).StartsWith("Argent City is the liveliest city in Ascaron.");

        PushMotion(point);
        shaitan.HitBox.EmitSignal(Control.SignalName.MouseEntered);
        await WaitForFrames(2);

        AssertThat(ZoomedCities(areas)).ContainsExactly(ShaitanCityIndex);
        AssertThat(shaitan.Piece.Texture.ResourcePath).IsEqual("res://Features/Lobby/Create/Assets/city_shaitan.png");
        AssertThat(screen.Block.Subtitle.Text).StartsWith("Shaitan City, which is located in the south of Ascaron");

        shaitan.HitBox.EmitSignal(Control.SignalName.MouseExited);
        await WaitForFrames(1);

        AssertThat(ZoomedCities(areas)).IsEmpty();
        AssertThat(screen.Block.Subtitle.Text).StartsWith("Argent City is the liveliest city in Ascaron.");

        shaitan.HitBox.EmitSignal(Control.SignalName.MouseEntered);
        PushClick(point);
        await WaitForFrames(2);

        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Confirm);
        AssertThat(screen.StartQuestion.GetParsedText()).IsEqual("Start as Kestrel in Shaitan City?");
    }

    [TestCase]
    public async Task The_left_city_piece_draws_above_the_right_piece_and_below_the_top_piece()
    {
        var scene = await OpenCity();
        var areas = scene.Screen.CityMap.GetChildren().OfType<CityArea>().ToList();

        AssertThat(areas[ArgentCityIndex].ZIndex).IsGreater(areas[ShaitanCityIndex].ZIndex);
        AssertThat(areas[ArgentCityIndex].ZIndex).IsLess(areas[IcicleCityIndex].ZIndex);
    }

    [TestCase]
    public async Task The_first_city_choice_fits_the_block_to_the_question_at_once()
    {
        var scene = await OpenCity();
        var screen = scene.Screen;
        var shaitan = screen.CityMap.GetChildren().OfType<CityArea>().ToList()[ShaitanCityIndex];

        shaitan.EmitSignal(CityArea.SignalName.Chosen);
        await WaitForFrames(2);

        AssertThat(screen.Block.Pages.Size.Y).IsEqual(screen.ConfirmPage.GetCombinedMinimumSize().Y);
    }

    [TestCase]
    public async Task The_chosen_city_stays_zoomed_alone_until_cancel_zooms_it_out()
    {
        var scene = await OpenCity();
        var screen = scene.Screen;
        var areas = screen.CityMap.GetChildren().OfType<CityArea>().ToList();
        var argent = areas[ArgentCityIndex];
        var shaitan = areas[ShaitanCityIndex];
        var argentRect = argent.HitBox.GetGlobalRect();
        var argentPoint = argentRect.Position + argentRect.Size * new Vector2(0.15f, 0.5f);

        shaitan.HitBox.EmitSignal(Control.SignalName.MouseEntered);
        PushClick(shaitan.HitBox.GetGlobalRect().GetCenter());
        shaitan.HitBox.EmitSignal(Control.SignalName.MouseExited);
        await WaitForFrames(2);

        argent.HitBox.EmitSignal(Control.SignalName.MouseEntered);
        PushClick(argentPoint);
        await WaitForFrames(2);

        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Confirm);
        AssertThat(ZoomedCities(areas)).ContainsExactly(ShaitanCityIndex);
        AssertThat(screen.StartQuestion.GetParsedText()).IsEqual("Start as Kestrel in Shaitan City?");

        screen.ConfirmCancelButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        AssertThat(screen.Flow.Step).IsEqual(CreationStep.City);
        AssertThat(ZoomedCities(areas)).IsEmpty();
    }

    [TestCase]
    public async Task Confirm_sends_the_new_character_and_a_success_selects_it_on_character_select()
    {
        var scene = await OpenCity();
        var screen = scene.Screen;

        screen.HairStepper.NextButton.EmitSignal(BaseButton.SignalName.Pressed);
        SelectCity(screen, ArgentCityIndex);
        screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        var command = _connection.Sent.OfType<CreateCharacterCommand>().Single();

        AssertThat(command.CharacterName).IsEqual("Kestrel");
        AssertThat(command.Birthplace).IsEqual("Argent City");
        AssertThat(command.TypeId).IsEqual(1);
        AssertThat(command.HairId).IsEqual(2001);
        AssertThat(command.FaceId).IsEqual(2554);
        AssertThat(screen.CreatingPage.Visible).IsTrue();

        _connection.Publish(new CharacterCreatedEvent());
        await WaitForFrames(SceneChangeFrames);

        var select = _tree.CurrentScene as CharacterSelectScene;

        AssertThat(select).OverrideFailureMessage("a created character did not go back to select").IsNotNull();
        await WaitUntil(() => select!.Stands.GetChildren().OfType<CharacterStand>().ElementAt(1).IsOccupied);

        var stands = select!.Stands.GetChildren().OfType<CharacterStand>().ToList();

        AssertThat(stands[1].IsOccupied).IsTrue();
        AssertThat(stands[1].Nameplate.NameLabel.Text).IsEqual("Kestrel");
        AssertThat(select.CharacterSelectScreen.PrimaryButton.Text).IsEqual("ENTER WORLD");
        AssertThat(select.CharacterSelectScreen.DeleteButton.Disabled).IsFalse();
    }

    [TestCase]
    public async Task A_name_in_use_shows_the_server_text_and_goes_back_to_the_look()
    {
        var scene = await OpenCity();
        var screen = scene.Screen;

        SelectCity(screen, ArgentCityIndex);
        screen.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);

        _connection.Publish(new CreateCharacterFailedEvent(ServerErrorCode.CharacterNameTaken));
        await WaitForFrames(1);

        AssertThat(screen.MessagePopup.Visible).IsTrue();
        AssertThat(screen.MessagePopup.MessageLabel.Text).IsEqual("A character with this name already exists.");
        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Look);
        AssertThat(screen.NameEdit.Text).IsEqual("Kestrel");
    }

    [TestCase]
    public async Task The_look_step_shows_the_model_on_a_panel_with_centered_turn_buttons_and_face_front_in_the_upper_right_corner()
    {
        var scene = await OpenLook();
        var screen = scene.Screen;
        var panel = screen.ModelPanel.GetGlobalRect();
        var model = screen.DragArea.GetGlobalRect();
        var turnLeft = screen.TurnLeftButton.GetGlobalRect();
        var turnRight = screen.TurnRightButton.GetGlobalRect();
        var faceFront = screen.FaceFrontButton.GetGlobalRect();

        AssertThat(screen.ModelPanel.Visible).IsTrue();
        AssertThat(panel.Encloses(model)).IsTrue();
        AssertThat(panel.Encloses(faceFront)).IsTrue();
        AssertThat(model.Intersects(turnLeft) || model.Intersects(turnRight)).IsFalse();
        AssertThat((turnLeft.Position.X + turnRight.End.X) / 2f).IsEqualApprox(panel.GetCenter().X, 1f);
        AssertThat(faceFront.Position.Y - panel.Position.Y).IsLess(turnLeft.Position.Y - panel.Position.Y);
        AssertThat(panel.End.X - faceFront.End.X).IsLess(panel.End.X - turnRight.End.X);
        AssertThat(faceFront.GetCenter().Y).IsLess(panel.GetCenter().Y);

        PushCancel();
        await WaitForFrames(1);

        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Paths);
        AssertThat(screen.ModelPanel.Visible).IsFalse();
    }

    [TestCase]
    public async Task Turn_buttons_and_a_drag_turn_the_model_and_face_front_turns_it_back()
    {
        var scene = await OpenLook();
        var screen = scene.Screen;

        screen.TurnRightButton.EmitSignal(BaseButton.SignalName.Pressed);
        AssertThat(screen.Flow.TurnDegrees).IsEqual(45f);

        var start = screen.DragArea.GetGlobalRect().GetCenter();

        PushButton(start, isPressed: true);
        _tree.Root.PushInput(new InputEventMouseMotion
        {
            Position = start + new Vector2(50f, 0f), GlobalPosition = start + new Vector2(50f, 0f),
            Relative = new Vector2(50f, 0f), ButtonMask = MouseButtonMask.Left,
        }, true);
        PushButton(start + new Vector2(50f, 0f), isPressed: false);
        await WaitForFrames(1);

        AssertThat(screen.Flow.TurnDegrees).IsEqualApprox(75f, 0.01f);
        AssertThat(Mathf.RadToDeg(screen.ModelStand.Rotation.Y)).IsEqualApprox(75f, 0.01f);

        screen.FaceFrontButton.EmitSignal(BaseButton.SignalName.Pressed);
        AssertThat(screen.Flow.TurnDegrees).IsEqual(0f);
    }

    [TestCase]
    public async Task Left_and_right_on_a_stepper_button_step_the_value_and_keep_the_focus()
    {
        var scene = await OpenLook();
        var stepper = scene.Screen.HairStepper;

        stepper.NextButton.GrabFocus();
        _tree.Root.PushInput(new InputEventAction { Action = "ui_left", Pressed = true });
        await WaitForFrames(1);

        AssertThat(scene.Screen.Flow.HairId).IsEqual(2007);
        AssertThat(stepper.ValueLabel.Text).IsEqual("Style 8 of 8");
        AssertThat(stepper.NextButton.HasFocus()).IsTrue();
    }

    [TestCase]
    public async Task The_dim_and_the_scrim_fade_to_the_level_of_each_step_and_all_steps_after_the_pick_share_one_dim()
    {
        var scene = await OpenPick();
        var screen = scene.Screen;

        await WaitSeconds(0.4);
        AssertThat(screen.Dim.Modulate.A).IsEqualApprox(0f, 0.01f);
        AssertThat(screen.MenuScrim.Modulate.A).IsEqualApprox(0.45f, 0.01f);

        screen.PickCharacter(LanceIndex);
        await WaitForFrames(1);
        AssertThat(screen.Dim.Modulate.A).IsLess(0.45f);

        await WaitSeconds(0.4);
        AssertThat(screen.Dim.Modulate.A).IsEqualApprox(0.45f, 0.01f);
        AssertThat(screen.MenuScrim.Modulate.A).IsEqualApprox(1f, 0.01f);

        screen.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitSeconds(0.4);
        AssertThat(screen.Flow.Step).IsEqual(CreationStep.Look);
        AssertThat(screen.Dim.Modulate.A).IsEqualApprox(0.45f, 0.01f);
    }

    private static CharacterSelectPayload CreatePayload()
    {
        return new CharacterSelectPayload(
            [new CharacterSlot("Existing", "Newbie", 1, 2, new CharacterLook(0, []))], SlotCap,
            HasSecurityCode: true);
    }

    private async Task<CharacterCreationScene> OpenPick()
    {
        _router.GoToCharacterCreation(CreatePayload());
        await WaitForFrames(SceneChangeFrames);

        var scene = (CharacterCreationScene)_tree.CurrentScene;

        await WaitUntil(() => IsSceneLoaded(scene));

        AssertThat(IsSceneLoaded(scene)).OverrideFailureMessage(
            $"the creation scene did not load in {LoadSecondsLimit} s").IsTrue();

        scene.Screen.StartButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(2);

        return scene;
    }

    private async Task<CharacterCreationScene> OpenLook()
    {
        var scene = await OpenPick();

        scene.Screen.PickCharacter(LanceIndex);
        scene.Screen.ContinueButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(1);

        return scene;
    }

    private async Task<CharacterCreationScene> OpenCity()
    {
        var scene = await OpenLook();

        TypeName(scene.Screen, "Kestrel");
        scene.Screen.ChooseCityButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitForFrames(2);

        AssertThat(scene.Screen.Flow.Step).IsEqual(CreationStep.City);

        return scene;
    }

    private static List<int> ZoomedCities(List<CityArea> areas)
    {
        return Enumerable.Range(0, areas.Count).Where(index => areas[index].IsZoomed).ToList();
    }

    private static void TypeName(CharacterCreationScreen screen, string name)
    {
        screen.NameEdit.Text = name;
        screen.NameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
    }

    private static void SelectCity(CharacterCreationScreen screen, int index)
    {
        screen.CityMap.GetChildren().OfType<CityArea>().ElementAt(index).HitBox
            .EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static Skeleton3D FindSkeleton(CharacterCreationScene scene, int characterIndex)
    {
        return scene.WorldRoot
            .FindChild(Naming(characterIndex), recursive: true, owned: false)!
            .FindChildren("*", nameof(Skeleton3D), recursive: true, owned: false)
            .OfType<Skeleton3D>()
            .First();
    }

    private static Transform3D[] ReadBonePoses(Skeleton3D skeleton)
    {
        return Enumerable.Range(0, skeleton.GetBoneCount()).Select(skeleton.GetBonePose).ToArray();
    }

    private static Vector2 FindCharacterPoint(CharacterCreationScene scene, int characterIndex)
    {
        var skeleton = FindSkeleton(scene, characterIndex);
        var middle = skeleton.GetBoneCount() / 4;

        return scene.Camera.UnprojectPosition(skeleton.ToGlobal(skeleton.GetBoneGlobalPose(middle).Origin));
    }

    private static string Naming(int characterIndex)
    {
        return OpenPKO.Contracts.Assets.Models.Naming.SkeletonContainer(
            OpenPKO.Contracts.Assets.Models.Naming.Geometry(StartingCharacterList.Characters[characterIndex].ScenePart.PartId));
    }

    private static float ReadLight(CharacterCreationScene scene, int characterIndex)
    {
        var mesh = (MeshInstance3D)scene.WorldRoot.FindChild(
            OpenPKO.Contracts.Assets.Models.Naming.Geometry(StartingCharacterList.Characters[characterIndex].ScenePart.PartId),
            recursive: true, owned: false)!;
        var tint = ((ShaderMaterial)mesh.Mesh.SurfaceGetMaterial(0)).GetShaderParameter("ambient_tint");

        return tint.VariantType == Variant.Type.Nil ? 1f : tint.AsVector3().X;
    }

    private static float ReadPosePosition(CharacterCreationScene scene, string clip)
    {
        var player = scene.WorldRoot.FindChildren("*", nameof(AnimationPlayer), recursive: true, owned: false)
            .OfType<AnimationPlayer>()
            .First(candidate => candidate.HasAnimation(clip));

        return (float)player.CurrentAnimationPosition;
    }

    private void PushMotion(Vector2 point)
    {
        _tree.Root.PushInput(new InputEventMouseMotion { Position = point, GlobalPosition = point }, true);
    }

    private void PushClick(Vector2 point)
    {
        _tree.Root.PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = true, Position = point, GlobalPosition = point,
        }, true);
        _tree.Root.PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = false, Position = point, GlobalPosition = point,
        }, true);
    }

    private void PushButton(Vector2 point, bool isPressed)
    {
        _tree.Root.PushInput(new InputEventMouseButton
        {
            ButtonIndex = MouseButton.Left, Pressed = isPressed, Position = point, GlobalPosition = point,
        }, true);
    }

    private static bool IsSceneLoaded(CharacterCreationScene scene)
    {
        return scene.WorldRoot.FindChild(Naming(LanceIndex), recursive: true, owned: false) != null
               && scene.Screen.CharacterRows.GetChildCount() == StartingCharacterList.Characters.Count;
    }

    private async Task WaitSeconds(double seconds)
    {
        await _tree.ToSignal(_tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    }

    private void PushCancel()
    {
        _tree.Root.PushInput(new InputEventAction { Action = CancelAction, Pressed = true });
    }

    private async Task WaitUntil(Func<bool> isDone)
    {
        var deadline = Stopwatch.GetTimestamp() + (long)(LoadSecondsLimit * Stopwatch.Frequency);

        while (!isDone() && Stopwatch.GetTimestamp() < deadline)
        {
            await WaitForFrames(1);
        }
    }

    private async Task WaitForFrames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _tree.ToSignal(_tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
