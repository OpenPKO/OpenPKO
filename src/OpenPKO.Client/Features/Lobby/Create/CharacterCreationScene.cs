using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Lobby.Create.Widgets;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Lobby.Create;

public partial class CharacterCreationScene : Node
{
    private const string SceneModelPath = "models/scene/login03.glb";

    private const int WaitingAction = 1;

    private const int AfterAnimations = 100;

    private const int TiltSearchSteps = 12;

    private static readonly Vector2[] EdgeChecks =
    [
        new(-1f, -1f), new(0f, -1f), new(1f, -1f),
        new(-1f, -0.5f), new(1f, -0.5f),
        new(-1f, 0f), new(1f, 0f),
    ];

    private const int RestPose = 1;

    private const int PointedPose = 2;

    private const int PointedStartFrame = 500;

    private const int PointedEndFrame = 600;

    private const double CameraMoveSeconds = 1.0;

    private const float LookZoom = 1.3f;

    private const float ModelMargin = 1.15f;

    private static readonly Vector2 LookFocus = new(480f, 60f);

    private readonly CancellationTokenSource _cancellationTokenSource = new();

    private readonly List<CharacterInScene> _characters = [];

    private readonly List<SceneSurface> _surfaces = [];

    private Session _session = null!;

    private IServerConnection _connection = null!;

    private ServerContent _content = null!;

    private SceneRouter _router = null!;

    private CharacterSelectPayload _payload = null!;

    private Localizer _localizer = null!;

    private CharacterTable _characterTable = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private Dictionary<int, string> _jobNames = [];

    private string _newbieJobName = string.Empty;

    private CharacterBody? _lookBody;

    private int _lookCharacterIndex = -1;

    private Transform3D _sceneCamera;

    private Transform3D _restCamera;

    private float _restFov;

    private Tween? _cameraMove;

    private bool _isLookView;

    private Vector2? _pointer;

    [Export] public CharacterCreationScreen Screen { get; set; } = null!;

    [Export] public Camera3D Camera { get; set; } = null!;

    [Export] public Node3D WorldRoot { get; set; } = null!;

    [Export] public float LowestViewDegrees { get; set; } = 19.5f;

    [Export] public float RightTurnDegrees { get; set; } = 2f;

    [Export] public float RestPoseSpeed { get; set; } = 1f;

    [Export] public float PointedPoseSpeed { get; set; } = 0.5f;

    public void Setup(Session session, IServerConnection connection, ServerContent content, SceneRouter router,
        CharacterSelectPayload payload, Localizer localizer)
    {
        _session = session;
        _connection = connection;
        _content = content;
        _router = router;
        _payload = payload;
        _localizer = localizer;
    }

    public override async void _Ready()
    {
        ProcessPriority = AfterAnimations;

        _sceneCamera = new Transform3D(
            new Basis(Vector3.Up, -Mathf.DegToRad(RightTurnDegrees)) * Camera.Transform.Basis, Camera.Transform.Origin);
        _restFov = Camera.Fov;

        GetViewport().SizeChanged += FrameScene;
        FrameScene();

        Screen.Closed += GoBack;
        Screen.StepShown += ShowStep;
        Screen.LookChanged += ShowLook;
        Screen.CharacterCreated += GoToSelectWithNewCharacter;

        var sceneLoad = LoadSceneModel();

        try
        {
            await LoadTables(_cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            Log.Error("the tables of character creation did not load", exception);
        }

        Screen.Setup(_connection, _localizer, ListStartingCharacterNames(), _jobNames);
        ShowPortraits();

        await sceneLoad;
    }

    public static async Task LoadFiles(ServerContent content, CancellationToken cancellationToken)
    {
        if (!File.Exists(Path.Combine(content.ContentRoot.Folder, SceneModelPath)))
        {
            return;
        }

        try
        {
            await Task.WhenAll(content.ModelFactory.Import(SceneModelPath, ImportLevel.Preload, cancellationToken),
                ImportPortraitFiles(content, cancellationToken));
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                Log.Info($"the creation scene {SceneModelPath} did not load before it opens: {exception.Message}");
            }
        }
    }

    public override void _ExitTree()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
    }

    public override void _Process(double delta)
    {
        foreach (var character in _characters)
        {
            character.FollowCarrier();
        }

        var step = Screen.Flow.Step;

        if (step == CreationStep.Pick)
        {
            ShowPointedCharacter();
            PlaceCharacterAreas();
        }
        else
        {
            LightCharacter(step == CreationStep.Paths ? Screen.ChosenCharacterIndex : -1);
        }
    }

    public override void _Input(InputEvent received)
    {
        if (received is InputEventMouseMotion motion)
        {
            _pointer = motion.Position;
        }
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (Screen.Flow.Step != CreationStep.Pick
            || received is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            return;
        }

        var index = FindCharacterAt(click.Position);

        if (index < 0)
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        Screen.PickCharacter(index);
    }

    private int FindCharacterAt(Vector2 onViewport)
    {
        var origin = Camera.ProjectRayOrigin(onViewport);
        var direction = Camera.ProjectRayNormal(onViewport);
        var nearest = float.MaxValue;
        var picked = -1;

        for (var index = 0; index < _characters.Count; index++)
        {
            if (_characters[index].MeasureBox() is not { } box
                || !box.IntersectsSegment(origin, origin + (direction * Camera.Far)))
            {
                continue;
            }

            var distance = origin.DistanceSquaredTo(box.GetCenter());

            if (distance < nearest)
            {
                nearest = distance;
                picked = index;
            }
        }

        return picked;
    }

    private static async Task ImportPortraitFiles(ServerContent content, CancellationToken cancellationToken)
    {
        var reader = content.TableReader;
        var characterTable = await reader.ReadCharacters(cancellationToken);
        var rigTable = await reader.ReadRigs(cancellationToken);
        var itemTable = await reader.ReadItems(cancellationToken);

        await Task.WhenAll(StartingCharacterList.Characters
            .Select(character => characterTable.TryGetById(character.Look.TypeId, out var entry)
                ? CharacterBody.ImportFiles(entry, character.ToPortraitLook(), content.ModelFactory, rigTable, itemTable,
                    cancellationToken)
                : Task.CompletedTask));
    }

    private void ShowPortraits()
    {
        if (_characterTable == null)
        {
            return;
        }

        for (var index = 0; index < Screen.Characters.Count && index < Screen.CharacterDescriptionRows.Count; index++)
        {
            var character = Screen.Characters[index];

            if (!_characterTable.TryGetById(character.Look.TypeId, out var entry))
            {
                continue;
            }

            var body = CharacterBody.Load(entry, character.ToPortraitLook(), _content.ModelFactory, _rigTable, _itemTable,
                usesMainThreadBudget: false);

            Screen.CharacterDescriptionRows[index].ShowModel(body.Root, character.Portrait.Height);
            body.SwitchStance(true);
            body.PlayAction(WaitingAction, PlayMode.Loop);
        }
    }

    private async Task LoadTables(CancellationToken cancellationToken)
    {
        var reader = _content.TableReader;

        _characterTable = await reader.ReadCharacters(cancellationToken);
        _rigTable = await reader.ReadRigs(cancellationToken);
        _itemTable = await reader.ReadItems(cancellationToken);

        var jobs = await reader.ReadJobs(cancellationToken);

        _jobNames = jobs.ToDictionary(job => job.Id, job => job.Name);
        _newbieJobName = _jobNames.GetValueOrDefault(StartingCharacterList.NewbieJobId, string.Empty);
    }

    private IReadOnlyList<string> ListStartingCharacterNames()
    {
        return Screen.Characters
            .Select(character => _characterTable != null && _characterTable.TryGetById(character.Look.TypeId, out var entry)
                ? entry.Name
                : character.TextKey)
            .ToList();
    }

    private async Task LoadSceneModel()
    {
        var factory = _content.ModelFactory;

        try
        {
            await factory.Import(SceneModelPath, ImportLevel.Needed, _cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception exception)
        {
            Log.Error($"the creation scene {SceneModelPath} did not load", exception);

            return;
        }

        if (!IsInsideTree() || factory.Instantiate(SceneModelPath) is not { } model)
        {
            Log.Warning($"the creation scene {SceneModelPath} did not open");

            return;
        }

        WorldRoot.AddChild(model);

        foreach (var character in Screen.Characters)
        {
            _characters.Add(CharacterInScene.Find(model, character.ScenePart));
        }

        CharacterBody.OwnMaterials(model, _characters.SelectMany(character => character.Meshes));
        FindSurfaces(model);
        FrameScene();

        foreach (var character in _characters)
        {
            character.FollowCarrier();
            character.PlayPose(RestPose, RestPoseSpeed);
        }
    }

    private void ShowPointedCharacter()
    {
        var underPointer = _pointer is { } pointer
                           && GetViewport().GuiGetHoveredControl() is null or CharacterArea
            ? FindCharacterAt(pointer)
            : -1;

        for (var index = 0; index < _characters.Count; index++)
        {
            var area = index < Screen.CharacterAreas.Count ? Screen.CharacterAreas[index] : null;
            var isPointed = index == underPointer || (area?.HasFocus() ?? false);

            _characters[index].ShowPointed(isPointed, isPointed ? PointedPoseSpeed : RestPoseSpeed);
            _characters[index].SetLit(isPointed);
        }
    }

    private void LightCharacter(int characterIndex)
    {
        for (var index = 0; index < _characters.Count; index++)
        {
            _characters[index].SetLit(index == characterIndex);
        }
    }

    private void PlaceCharacterAreas()
    {
        for (var index = 0; index < _characters.Count && index < Screen.CharacterAreas.Count; index++)
        {
            var area = Screen.CharacterAreas[index];
            var box = _characters[index].MeasureBox();

            area.Visible = box is { } shown && !Camera.IsPositionBehind(shown.GetCenter());

            if (area.Visible)
            {
                area.Cover(ProjectBox(box!.Value));
            }
        }
    }

    private Rect2 ProjectBox(Aabb box)
    {
        var rect = new Rect2(Camera.UnprojectPosition(box.GetEndpoint(0)), Vector2.Zero);

        for (var corner = 1; corner < 8; corner++)
        {
            rect = rect.Expand(Camera.UnprojectPosition(box.GetEndpoint(corner)));
        }

        return rect;
    }

    private void FrameScene()
    {
        var size = GetViewport().GetVisibleRect().Size;

        if (size.Y <= 0f)
        {
            return;
        }

        var aspect = size.X / size.Y;
        var halfHeight = Mathf.RadToDeg(Mathf.Atan(Mathf.Tan(Mathf.DegToRad(_restFov) / 2f) / aspect));
        var tilt = LimitTilt(Mathf.Max(0f, LowestViewDegrees - halfHeight), aspect);

        _restCamera = new Transform3D(TiltCamera(tilt), _sceneCamera.Origin);

        if (!_isLookView && _cameraMove?.IsRunning() != true)
        {
            Camera.Transform = _restCamera;
        }
    }

    private float LimitTilt(float tilt, float aspect)
    {
        if (_surfaces.Count == 0 || ShowsOnlyScene(tilt, aspect))
        {
            return tilt;
        }

        var shown = 0f;
        var hidden = tilt;

        for (var step = 0; step < TiltSearchSteps; step++)
        {
            var middle = (shown + hidden) / 2f;

            if (ShowsOnlyScene(middle, aspect))
            {
                shown = middle;
            }
            else
            {
                hidden = middle;
            }
        }

        return shown;
    }

    private bool ShowsOnlyScene(float tilt, float aspect)
    {
        var basis = TiltCamera(tilt);
        var halfWidth = Mathf.Tan(Mathf.DegToRad(_restFov) / 2f);

        return EdgeChecks.All(point => HitsScene(_sceneCamera.Origin,
            basis * new Vector3(point.X * halfWidth, point.Y * halfWidth / aspect, -1f)));
    }

    private bool HitsScene(Vector3 origin, Vector3 direction)
    {
        var nearest = float.MaxValue;
        var facesCamera = false;

        foreach (var surface in _surfaces)
        {
            var toWorld = surface.Instance.GlobalTransform;
            var toLocal = toWorld.AffineInverse();
            var hit = surface.Triangles.IntersectRay(toLocal * origin, toLocal.Basis * direction);

            if (hit.Count == 0)
            {
                continue;
            }

            var distance = origin.DistanceSquaredTo(toWorld * hit["position"].AsVector3());

            if (distance < nearest)
            {
                nearest = distance;
                facesCamera = (toWorld.Basis * hit["normal"].AsVector3()).Dot(direction) < 0f;
            }
        }

        return facesCamera;
    }

    private Basis TiltCamera(float tilt)
    {
        return _sceneCamera.Basis * new Basis(Vector3.Right, -Mathf.DegToRad(tilt));
    }

    private void FindSurfaces(Node model)
    {
        foreach (var instance in model.FindChildren("*", nameof(MeshInstance3D), owned: false)
                     .OfType<MeshInstance3D>()
                     .Where(candidate => candidate.Skin == null && candidate.Mesh != null && IsSolid(candidate.Mesh)))
        {
            _surfaces.Add(new SceneSurface(instance, instance.Mesh.GenerateTriangleMesh()));
        }
    }

    private static bool IsSolid(Mesh mesh)
    {
        return Enumerable.Range(0, mesh.GetSurfaceCount()).All(surface =>
            mesh.SurfaceGetMaterial(surface) is not ShaderMaterial { Shader: { } shader }
            || !ModelShaderBuilder.IsBlended(shader));
    }

    private void ShowStep()
    {
        var step = Screen.Flow.Step;
        var isLook = step == CreationStep.Look;

        if (step != CreationStep.Pick)
        {
            var chosen = step == CreationStep.Intro ? -1 : Screen.ChosenCharacterIndex;

            for (var index = 0; index < _characters.Count; index++)
            {
                _characters[index].ShowPointed(index == chosen, index == chosen ? PointedPoseSpeed : RestPoseSpeed);
            }
        }

        MoveCamera(isLook);

        if (isLook)
        {
            ShowLook();
        }
        else
        {
            HideLookBody();
        }
    }

    private void ShowLook()
    {
        var characterIndex = Screen.ChosenCharacterIndex;

        if (Screen.Flow.Step != CreationStep.Look || characterIndex < 0)
        {
            return;
        }

        var look = BuildLook();

        if (_lookBody == null || _lookCharacterIndex != characterIndex)
        {
            ShowLookBody(characterIndex, look);
        }
        else
        {
            _lookBody.ChangeLook(look);
        }

        TurnLookStand();
    }

    private void ShowLookBody(int characterIndex, CharacterLook look)
    {
        HideLookBody();

        if (_characterTable == null
            || !_characterTable.TryGetById(Screen.Characters[characterIndex].Look.TypeId, out var entry))
        {
            return;
        }

        var body = CharacterBody.Load(entry, look, _content.ModelFactory, _rigTable, _itemTable,
            usesMainThreadBudget: false);

        body.SwitchStance(false);
        Screen.ModelStand.AddChild(body.Root);
        body.PlayAction(WaitingAction, PlayMode.Loop);
        FrameModel(entry.Size.Height);

        _lookBody = body;
        _lookCharacterIndex = characterIndex;

        if (characterIndex < _characters.Count)
        {
            _characters[characterIndex].SetShown(false);
        }
    }

    private void HideLookBody()
    {
        if (_lookBody != null)
        {
            Screen.ModelStand.RemoveChild(_lookBody.Root);
            _lookBody.Root.QueueFree();
            _lookBody = null;
        }

        if (_lookCharacterIndex >= 0 && _lookCharacterIndex < _characters.Count)
        {
            _characters[_lookCharacterIndex].SetShown(true);
        }

        _lookCharacterIndex = -1;
    }

    private void TurnLookStand()
    {
        Screen.ModelStand.Rotation = new Vector3(0f, Mathf.DegToRad(Screen.Flow.TurnDegrees), 0f);
    }

    private void FrameModel(float bodyHeight)
    {
        var camera = Screen.ModelCamera;
        var shown = bodyHeight * ModelMargin;
        var distance = shown / 2f / Mathf.Tan(Mathf.DegToRad(camera.Fov) / 2f);

        camera.Position = new Vector3(0f, bodyHeight / 2f, distance);
        camera.Rotation = Vector3.Zero;
    }

    private CharacterLook BuildLook()
    {
        var equipment = new int[(int)EquipmentSlot.Face + 1];

        equipment[(int)EquipmentSlot.Face] = Screen.Flow.FaceId;

        return new CharacterLook(Screen.Flow.HairId, equipment);
    }

    private void MoveCamera(bool toCharacter)
    {
        if (toCharacter == _isLookView)
        {
            return;
        }

        _isLookView = toCharacter;

        var from = Camera.Transform;
        var fromFov = Camera.Fov;
        var to = _restCamera;
        var toFov = _restFov;

        if (toCharacter && Screen.ChosenCharacterIndex is var index and >= 0 && index < _characters.Count
            && _characters[index].MeasureBox() is { } box)
        {
            toFov = Mathf.RadToDeg(2f * Mathf.Atan(Mathf.Tan(Mathf.DegToRad(_restFov) / 2f) / LookZoom));
            to = new Transform3D(AimAt(box.GetCenter(), toFov), _restCamera.Origin);
        }

        _cameraMove?.Kill();
        _cameraMove = CreateTween();
        _cameraMove.TweenMethod(Callable.From<float>(weight =>
            {
                Camera.Transform = from.InterpolateWith(to, weight);
                Camera.Fov = Mathf.Lerp(fromFov, toFov, weight);
            }), 0f, 1f, CameraMoveSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.InOut);
    }

    private Basis AimAt(Vector3 target, float fov)
    {
        var size = GetViewport().GetVisibleRect().Size;
        var aspect = size.X / Mathf.Max(size.Y, 1f);
        var restHalf = MeasureHalfAngles(_restFov, aspect);
        var zoomedHalf = MeasureHalfAngles(fov, aspect);
        var toTarget = _restCamera.Basis.Inverse() * (target - _restCamera.Origin);
        var targetYaw = Mathf.Atan2(toTarget.X, -toTarget.Z);
        var targetPitch = Mathf.Atan2(toTarget.Y, new Vector2(toTarget.X, toTarget.Z).Length());
        var focusOnScreen = new Vector2(LookFocus.X / Mathf.Max(size.X, 1f),
            0.5f + (LookFocus.Y / Mathf.Max(size.Y, 1f)));
        var focusYaw = Mathf.Atan(((2f * focusOnScreen.X) - 1f) * Mathf.Tan(zoomedHalf.X));
        var focusPitch = Mathf.Atan((1f - (2f * focusOnScreen.Y)) * Mathf.Tan(zoomedHalf.Y));
        var yawRoom = Mathf.Max(0f, restHalf.X - zoomedHalf.X);
        var pitchRoom = Mathf.Max(0f, restHalf.Y - zoomedHalf.Y);
        var yaw = Mathf.Clamp(targetYaw - focusYaw, -yawRoom, yawRoom);
        var pitch = Mathf.Clamp(targetPitch - focusPitch, -pitchRoom, pitchRoom);

        return _restCamera.Basis * new Basis(Vector3.Up, -yaw) * new Basis(Vector3.Right, pitch);
    }

    private Vector2 MeasureHalfAngles(float fov, float aspect)
    {
        var tanFov = Mathf.Tan(Mathf.DegToRad(fov) / 2f);
        var isWidthFov = Camera.KeepAspect == Camera3D.KeepAspectEnum.Width;

        return new Vector2(
            Mathf.Atan(isWidthFov ? tanFov : tanFov * aspect),
            Mathf.Atan(isWidthFov ? tanFov / aspect : tanFov));
    }

    private void GoBack()
    {
        _router.GoToCharacterSelect(_payload);
    }

    private void GoToSelectWithNewCharacter()
    {
        var flow = Screen.Flow;
        var typeId = flow.StartingCharacter?.TypeId ?? 0;
        var created = new CharacterSlot(flow.CharacterName, _newbieJobName, StartingCharacterList.StartLevel, typeId,
            BuildLook());
        var characters = _payload.Characters.Append(created).ToList();

        _router.GoToCharacterSelect(_payload with
        {
            Characters = characters,
            SelectedIndex = characters.Count - 1,
            EntryFailureText = null,
        });
    }

    private record SceneSurface(MeshInstance3D Instance, TriangleMesh Triangles);

    private class CharacterInScene
    {
        private const float BoneBoxMargin = 0.3f;

        private readonly List<PosedPart> _parts = [];

        private readonly List<MeshInstance3D> _meshes = [];

        private bool _isLit;

        private MeshInstance3D? _mesh;

        private AnimationPlayer? _carrierPlayer;

        private Node3D? _carrier;

        private Node3D? _skeletonContainer;

        private Skeleton3D? _skeleton;

        private CharacterScenePart _scenePart = null!;

        private int _pose;

        public IReadOnlyList<MeshInstance3D> Meshes => _meshes;

        public static CharacterInScene Find(Node model, CharacterScenePart scenePart)
        {
            var character = new CharacterInScene { _scenePart = scenePart };
            var name = Naming.Geometry(scenePart.PartId);

            character._mesh = model.FindChild(name, recursive: true, owned: false) as MeshInstance3D;
            character._skeletonContainer = model.FindChild(Naming.SkeletonContainer(name), recursive: true, owned: false)
                as Node3D;
            character._skeleton = character._skeletonContainer?
                .FindChildren("*", nameof(Skeleton3D), recursive: true, owned: false)
                .OfType<Skeleton3D>()
                .FirstOrDefault();
            character.AddPart(model, scenePart.PartId);

            if (scenePart.FollowerPartId is { } follower)
            {
                character.AddPart(model, follower);
            }

            if (scenePart.CarrierDummyId is { } carrierId)
            {
                var dummyName = Naming.Dummy(carrierId);

                character._carrier = model.FindChild(dummyName, recursive: true, owned: false) as Node3D;
                character._carrierPlayer = FindPlayer(model, dummyName);
            }

            if (character._mesh == null)
            {
                Log.Warning($"the creation scene has no character part {name}");
            }

            return character;
        }

        public Aabb? MeasureBox()
        {
            if (_skeleton is { } skeleton && skeleton.GetBoneCount() > 0)
            {
                var box = new Aabb(skeleton.ToGlobal(skeleton.GetBoneGlobalPose(0).Origin), Vector3.Zero);

                for (var bone = 1; bone < skeleton.GetBoneCount(); bone++)
                {
                    box = box.Expand(skeleton.ToGlobal(skeleton.GetBoneGlobalPose(bone).Origin));
                }

                return box.Grow(BoneBoxMargin);
            }

            return _mesh is { } mesh ? mesh.GlobalTransform * mesh.GetAabb() : null;
        }

        public void FollowCarrier()
        {
            if (_carrier != null && _skeletonContainer != null)
            {
                _skeletonContainer.GlobalTransform = _carrier.GlobalTransform;
            }
        }

        public void SetShown(bool isShown)
        {
            if (_mesh != null)
            {
                _mesh.Visible = isShown;
            }
        }

        public void SetLit(bool isLit)
        {
            if (_isLit == isLit)
            {
                return;
            }

            _isLit = isLit;

            var tint = isLit ? Vector3.One + CharacterBody.HighlightBrightness : Vector3.One;

            foreach (var mesh in _meshes)
            {
                CharacterBody.SetAmbientTint(mesh, tint);
            }
        }

        public void ShowPointed(bool isPointed, float speed)
        {
            var pose = isPointed ? PointedPose : RestPose;

            if (pose == _pose)
            {
                return;
            }

            if (isPointed)
            {
                _carrierPlayer?.Pause();
            }
            else
            {
                _carrierPlayer?.Play();
            }

            PlayPose(pose, speed);
        }

        public void PlayPose(int pose, float speed)
        {
            _pose = pose;

            var frames = pose == PointedPose
                ? new FrameSection(PointedStartFrame, PointedEndFrame)
                : new FrameSection(0, _scenePart.RestEndFrame);

            var start = frames.Start / AnimationRate.FramesPerSecond;
            var end = frames.End / AnimationRate.FramesPerSecond;
            var offset = pose == RestPose && _carrierPlayer != null
                ? _carrierPlayer.CurrentAnimationPosition % (end - start)
                : 0.0;

            foreach (var part in _parts)
            {
                part.Player.PlaySection(part.Clip, start, end, customSpeed: speed);
                part.Player.Seek(start + offset, update: true);
            }
        }

        private void AddPart(Node model, uint partId)
        {
            var clip = Naming.Geometry(partId);

            if (model.FindChild(clip, recursive: true, owned: false) is MeshInstance3D mesh)
            {
                _meshes.Add(mesh);
            }

            if (FindPlayer(model, clip) is { } player)
            {
                _parts.Add(new PosedPart(player, clip));
            }
        }

        private static AnimationPlayer? FindPlayer(Node model, string clip)
        {
            return model.FindChildren("*", nameof(AnimationPlayer), recursive: true, owned: false)
                .OfType<AnimationPlayer>()
                .FirstOrDefault(player => player.HasAnimation(clip));
        }

        private record PosedPart(AnimationPlayer Player, string Clip);

        private record FrameSection(int Start, int End);
    }
}
