using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Account.Data;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Lobby.Select;

public partial class CharacterSelectScene : Node
{
    private const string EffectModelFolder = "models/effect";

    private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

    private readonly List<CharacterStand> _stands = [];

    private readonly List<CharacterSlot> _characters = [];

    private Transform3D _restingCamera;

    private CharacterStand? _selected;

    private int? _characterToSelect;

    private Session _session = null!;

    private IServerConnection _connection = null!;

    private ServerContent _content = null!;

    private SceneRouter _router = null!;

    private CharacterSelectPayload _payload = null!;

    private Localizer _localizer = null!;

    private ClientSettings _settings = null!;

    private AudioSystem _audio = null!;

    private EffectRenderer _effectRenderer = null!;

    [Export] public CharacterSelectScreen CharacterSelectScreen { get; set; } = null!;

    [Export] public Camera3D Camera { get; set; } = null!;

    [Export] public Node3D WorldRoot { get; set; } = null!;

    [Export] public Node3D Stands { get; set; } = null!;

    [Export] public DirectionalLight3D SelectionLight { get; set; } = null!;

    [Export] public float VerticalFovDegrees { get; set; } = 70f;

    public void Setup(Session session, IServerConnection connection, ServerContent content, SceneRouter router,
        CharacterSelectPayload payload, Localizer localizer, ClientSettings settings, AudioSystem audio)
    {
        _session = session;
        _connection = connection;
        _content = content;
        _router = router;
        _payload = payload;
        _localizer = localizer;
        _settings = settings;
        _audio = audio;

        _characters.AddRange(payload.Characters);
        _characterToSelect = payload.SelectedIndex;
    }

    public static async Task LoadFiles(ServerContent content, IReadOnlyList<CharacterSlot> characters,
        CancellationToken cancellationToken)
    {
        try
        {
            await ImportFiles(content, characters, cancellationToken);
        }
        catch (Exception exception)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                Log.Info($"the select screen files did not load before it opens: {exception.Message}");
            }
        }
    }

    private static async Task ImportFiles(ServerContent content, IReadOnlyList<CharacterSlot> characters,
        CancellationToken cancellationToken)
    {
        var tableReader = content.TableReader;
        var characterRead = tableReader.ReadCharacters(cancellationToken);
        var rigRead = tableReader.ReadRigs(cancellationToken);
        var itemRead = tableReader.ReadItems(cancellationToken);
        var refineEffectRead = tableReader.ReadRefineEffects(cancellationToken);
        var gemRead = tableReader.ReadGems(cancellationToken);
        var characterTable = await characterRead;
        var rigTable = await rigRead;
        var itemTable = await itemRead;
        var bodies = characters
            .Select(character => characterTable.TryGetById(character.TypeId, out var entry)
                ? CharacterBody.ImportFiles(entry, character.Look, content.ModelFactory, rigTable, itemTable,
                    cancellationToken)
                : Task.CompletedTask);
        var defaultBodies = ListPlayerEntries(characterTable).Select(entry =>
            CharacterBody.ImportFiles(entry, look: null, content.ModelFactory, rigTable, itemTable,
                cancellationToken));

        await Task.WhenAll(bodies.Concat(defaultBodies).Append(refineEffectRead).Append(gemRead));
    }

    public static async Task WarmModelCache(ServerContent content)
    {
        try
        {
            var tableReader = content.TableReader;
            var characterTable = await tableReader.ReadCharacters();
            var rigTable = await tableReader.ReadRigs();
            var itemTable = await tableReader.ReadItems();
            var files = await Task.Run(() => ListWarmUpFiles(content, characterTable, rigTable, itemTable));
            var factory = content.ModelFactory;

            await Task.WhenAll(files.Parts
                .Select(part => factory.WarmCacheBaked(part.Path, part.RigPath, CancellationToken.None))
                .Concat(files.EffectModels.Select(path => factory.WarmCache(path, CancellationToken.None))));
        }
        catch (Exception exception)
        {
            Log.Warning($"the model cache warm-up stopped: {exception.Message}");
        }
    }

    private static WarmUpFiles ListWarmUpFiles(ServerContent content, CharacterTable characterTable,
        RigTable rigTable, ItemTable itemTable)
    {
        var parts = ListPlayerEntries(characterTable)
            .Select(entry => rigTable.TryGetById(entry.Body.RigId, out var rig) ? rig : null)
            .OfType<RigEntry>()
            .SelectMany(rig => itemTable
                .Select(item => item.ModelPathFor(rig.Id))
                .OfType<string>()
                .Where(path => path.Length > 0)
                .Select(path => new PartFile(path, rig.SkeletonPath)))
            .DistinctBy(part => part.Path)
            .ToList();
        var effectFolder = Path.Combine(content.ContentRoot.Folder, EffectModelFolder);
        var effectModels = Directory.Exists(effectFolder)
            ? Directory.EnumerateFiles(effectFolder, "*.glb")
                .Select(file => $"{EffectModelFolder}/{Path.GetFileName(file)}")
                .ToList()
            : [];

        return new WarmUpFiles(parts, effectModels);
    }

    private static IEnumerable<CharacterEntry> ListPlayerEntries(CharacterTable characterTable)
    {
        return characterTable.Where(entry => entry is { StartingStats: not null, Body: PlayerBody });
    }

    public override void _Ready()
    {
        _stands.AddRange(Stands.GetChildren().OfType<CharacterStand>());

        _restingCamera = Camera.Transform;

        _effectRenderer = new EffectRenderer();
        _effectRenderer.Setup(_content.TextureCache, _content.ModelFactory, _content.EffectLibrary,
            _content.TableReader);
        WorldRoot.AddChild(_effectRenderer);

        _audio.PlayMusic(AudioSystem.LoginTrack);

        GetViewport().SizeChanged += KeepAspectRatio;
        KeepAspectRatio();

        foreach (var stand in _stands)
        {
            stand.Nameplate.Setup(_localizer);
            stand.ChangeShadowCast(_settings.ShadowQuality != ShadowQuality.Off);
            stand.Nameplate.Clicked += isDoubleClick => ClickStand(stand, isDoubleClick);
        }

        CharacterSelectScreen.Closed += GoBack;
        CharacterSelectScreen.EnterRequested += BeginPlay;
        CharacterSelectScreen.SelectionMoveRequested += MoveSelection;
        CharacterSelectScreen.MapEntered += GoToWorld;
        CharacterSelectScreen.NameplateFadeRequested += FadeNameplates;
        CharacterSelectScreen.DeleteRequested += OpenDelete;
        CharacterSelectScreen.CharacterDeleted += RemoveCharacter;
        CharacterSelectScreen.CreateRequested += GoToCreation;

        CharacterSelectScreen.Setup(_connection, _session.CurrentAccountName ?? string.Empty, _session.CurrentServer,
            _payload.HasSecurityCode, _payload.EntryFailureText, _localizer);

        ShowActions();
        ShowCharacters(0);

        if (_characters.Count < _payload.SlotCap)
        {
            _ = CharacterCreationScene.LoadFiles(_content, _cancellationTokenSource.Token);
        }
    }

    public override void _Process(double delta)
    {
        if (CharacterSelectScreen.IsDeleting && _selected != null)
        {
            CharacterSelectScreen.PlaceDimHole(_selected.ProjectCentre());
        }
    }

    public override void _ExitTree()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (received is not InputEventMouseButton
            {
                ButtonIndex: MouseButton.Left, Pressed: true
            } click)
        {
            return;
        }

        var stand = PickStand(click.Position);

        if (stand == null)
        {
            return;
        }

        GetViewport().SetInputAsHandled();

        ClickStand(stand, click.DoubleClick);
    }

    private async void ShowCharacters(int firstIndex)
    {
        try
        {
            await LoadCharacters(firstIndex, _cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            Log.Error("the characters broke while loading, so every character stands as a placeholder", exception);

            ShowPlaceholders(firstIndex);
        }
    }

    private async Task LoadCharacters(int firstIndex, CancellationToken cancellationToken)
    {
        var characterTable = await _content.TableReader.ReadCharacters(cancellationToken);
        var rigTable = await _content.TableReader.ReadRigs(cancellationToken);
        var itemTable = await _content.TableReader.ReadItems(cancellationToken);
        var refineEffectTable = await _content.TableReader.ReadRefineEffects(cancellationToken);
        var gemTable = await _content.TableReader.ReadGems(cancellationToken);

        for (var index = firstIndex; index < _stands.Count; index++)
        {
            if (index < _characters.Count)
            {
                _stands[index].ShowCharacter(_characters[index], characterTable, _content.ModelFactory, rigTable,
                    itemTable, refineEffectTable, gemTable, _content.TextureCache, _effectRenderer);
            }
            else
            {
                _stands[index].Clear();
            }
        }

        SelectPayloadCharacter();
    }

    private void SelectPayloadCharacter()
    {
        if (_characterToSelect is { } index && index >= 0 && index < _stands.Count)
        {
            SelectStand(_stands[index]);
        }

        _characterToSelect = null;
    }

    private void ShowPlaceholders(int firstIndex)
    {
        for (var index = firstIndex; index < _stands.Count; index++)
        {
            if (index < _characters.Count)
            {
                _stands[index].ShowPlaceholder(_characters[index]);
            }
            else
            {
                _stands[index].Clear();
            }
        }

        SelectPayloadCharacter();
    }

    private void BeginPlay()
    {
        if (_selected == null)
        {
            return;
        }

        var index = _stands.IndexOf(_selected);

        CharacterSelectScreen.BeginPlay(index, _characters[index].Name);
    }

    private void OpenDelete()
    {
        if (_selected == null)
        {
            return;
        }

        var index = _stands.IndexOf(_selected);

        CharacterSelectScreen.OpenDelete(index, _characters[index]);
    }

    private void RemoveCharacter(int characterIndex)
    {
        _characters.RemoveAt(characterIndex);

        _selected = null;

        foreach (var stand in _stands.Skip(characterIndex))
        {
            stand.Clear();
        }

        ShowActions();
        ShowCharacters(characterIndex);
    }

    private void GoToCreation()
    {
        _router.GoToCharacterCreation(_payload with
        {
            Characters = _characters.ToList(),
            HasSecurityCode = true,
            EntryFailureText = null,
            SelectedIndex = null,
        });
    }

    private void GoToWorld()
    {
        if (CharacterSelectScreen.EnteredMap is not { } enteredMap)
        {
            return;
        }

        _router.GoToWorld(new WorldPayload(enteredMap));
    }

    private void ClickStand(CharacterStand stand, bool isDoubleClick)
    {
        if (!stand.IsOccupied || !CharacterSelectScreen.CanSelectCharacters)
        {
            return;
        }

        GetViewport().GuiReleaseFocus();

        SelectStand(stand);

        if (isDoubleClick)
        {
            BeginPlay();
        }
    }

    private void MoveSelection(int step)
    {
        var occupied = _stands.Where(stand => stand.IsOccupied).ToList();

        if (occupied.Count == 0)
        {
            return;
        }

        var index = _selected == null
            ? (step > 0 ? 0 : occupied.Count - 1)
            : Math.Clamp(occupied.IndexOf(_selected) + step, 0, occupied.Count - 1);

        SelectStand(occupied[index]);
    }

    private void SelectStand(CharacterStand stand)
    {
        if (!stand.IsOccupied || stand == _selected)
        {
            return;
        }

        _selected = stand;

        foreach (var other in _stands.Where(candidate => candidate != stand && candidate.IsOccupied))
        {
            other.Deselect();
        }

        stand.Select(SelectionLight.LightCullMask);

        ShowActions();
    }

    private void FadeNameplates(NameplateFade fade)
    {
        foreach (var stand in _stands)
        {
            stand.Nameplate.ShowFaded(fade == NameplateFade.All
                                      || (fade == NameplateFade.AllButSelected && stand != _selected));
        }
    }

    private void ShowActions()
    {
        var characterCount = _characters.Count;
        var usableSlots = Math.Min(_payload.SlotCap, _stands.Count);

        CharacterSelectScreen.ShowActions(_selected != null, characterCount < usableSlots, characterCount > 0);
    }

    private CharacterStand? PickStand(Vector2 onViewport)
    {
        var ray = PhysicsRayQueryParameters3D.Create(
            Camera.ProjectRayOrigin(onViewport),
            Camera.ProjectPosition(onViewport, Camera.Far));

        var hit = Camera.GetWorld3D().DirectSpaceState.IntersectRay(ray);

        return hit.Count > 0 ? hit["collider"].As<GodotObject>() as CharacterStand : null;
    }

    private void KeepAspectRatio()
    {
        var size = GetViewport().GetVisibleRect().Size;

        if (size.Y <= 0f)
        {
            return;
        }

        var forward = -_restingCamera.Basis.Z;
        var pullBack = CameraFraming.MeasurePullBack(
            Camera.Fov, size.X / size.Y, VerticalFovDegrees, MeasureNearestStand(forward));

        Camera.Transform = new Transform3D(_restingCamera.Basis, _restingCamera.Origin - (forward * pullBack));
    }

    private float MeasureNearestStand(Vector3 forward)
    {
        var nearest = float.MaxValue;

        foreach (var stand in _stands)
        {
            nearest = Mathf.Min(nearest, (stand.GlobalPosition - _restingCamera.Origin).Dot(forward));
        }

        return nearest == float.MaxValue ? 0f : nearest;
    }

    private void GoBack()
    {
        _router.LeaveServer();
    }

    private record PartFile(string Path, string RigPath);

    private record WarmUpFiles(List<PartFile> Parts, List<string> EffectModels);
}
