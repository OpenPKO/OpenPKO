using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Models.Animations;
using OpenPKO.Client.Rendering.Models.Gltf;
using OpenPKO.Client.Rendering.Models.Materials;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Assets.Models;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Characters.Bodies;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Characters;

public class CharacterBody : IFollowedObject
{
    private const string CapsuleName = "Capsule";

    private const string DummyPattern = "dummy_*";

    private const string SkeletonName = "Skeleton3D";

    private const uint GripDummy = 0;

    private const uint BackHangDummy = 3;

    private const uint BackDummy = 21;

    private const uint SecondBackDummy = 22;

    private const uint HipDummy = 23;

    private const int HeadSlot = 0;

    private const int BodySlotCount = 5;

    private const int ApparelSlotOffset = 19;

    private const int LeftHandSlot = 6;

    private const int RightHandSlot = 9;

    private const int EmptyHandItemType = 0;

    private const int SwordItemType = 1;

    private const int GreatswordItemType = 2;

    private const int BowItemType = 3;

    private const int FiregunItemType = 4;

    private const int BladeItemType = 5;

    private const int BoxingGlovesItemType = 6;

    private const int DaggerItemType = 7;

    private const int GoldPouchItemType = 8;

    private const int ShortStaffItemType = 9;

    private const int HammerItemType = 10;

    private const int ShieldItemType = 11;

    private const int AxeItemType = 18;

    private const int MetalPickaxeItemType = 19;

    private const int LightMaterialIndex = 1;

    private static readonly Dictionary<int, int> ApparelSlots = new()
    {
        [SwordItemType] = (int)EquipmentSlot.SwordApparel,
        [GreatswordItemType] = (int)EquipmentSlot.GreatswordApparel,
        [BowItemType] = (int)EquipmentSlot.BowApparel,
        [FiregunItemType] = (int)EquipmentSlot.GunApparel,
        [DaggerItemType] = (int)EquipmentSlot.DaggerApparel,
        [ShortStaffItemType] = (int)EquipmentSlot.StaffApparel,
        [ShieldItemType] = (int)EquipmentSlot.ShieldApparel,
    };

    private static readonly NodePath NoSkeleton = new NodePath();

    private static readonly StringName BaseMap = "base_map";

    private static readonly StringName RigidBind = "rigid_bind";

    private static readonly StringName UvOffset = "uv_offset";

    private static readonly StringName UvScrollStart = "uv_scroll_start";

    private static readonly StringName Highlight = "highlight";

    private static readonly StringName AmbientTint = "ambient_tint";

    public static readonly Vector3 HighlightBrightness = new Vector3(0.3f, 0.3f, 0.3f);

    private static readonly StringName[] RigidRows = ["rigid_row0", "rigid_row1", "rigid_row2"];

    private static readonly Dictionary<int, uint> LeftHandBackDummies = new Dictionary<int, uint>
    {
        [GreatswordItemType] = BackDummy,
        [BladeItemType] = BackDummy,
        [ShortStaffItemType] = BackDummy,
        [HammerItemType] = BackDummy,
        [SwordItemType] = SecondBackDummy,
        [BowItemType] = SecondBackDummy,
        [ShieldItemType] = SecondBackDummy,
        [FiregunItemType] = HipDummy,
        [DaggerItemType] = HipDummy,
        [GoldPouchItemType] = HipDummy,
    };

    private static readonly Dictionary<int, uint> RightHandBackDummies = new Dictionary<int, uint>
    {
        [SwordItemType] = BackDummy,
        [GreatswordItemType] = BackDummy,
        [BladeItemType] = BackDummy,
        [ShortStaffItemType] = BackDummy,
        [HammerItemType] = BackDummy,
        [BowItemType] = SecondBackDummy,
        [ShieldItemType] = SecondBackDummy,
        [AxeItemType] = SecondBackDummy,
        [MetalPickaxeItemType] = SecondBackDummy,
        [FiregunItemType] = HipDummy,
        [DaggerItemType] = HipDummy,
        [GoldPouchItemType] = HipDummy,
    };

    private static readonly WieldStance[] WieldStances =
    [
        new WieldStance(Stance.Fists, EmptyHandItemType, GoldPouchItemType),
        new WieldStance(Stance.Fists, EmptyHandItemType, BoxingGlovesItemType),
        new WieldStance(Stance.Fists, ShieldItemType, EmptyHandItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, SwordItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, BladeItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, ShortStaffItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, HammerItemType),
        new WieldStance(Stance.Sword, ShieldItemType, SwordItemType),
        new WieldStance(Stance.TwoHandSword, EmptyHandItemType, GreatswordItemType),
        new WieldStance(Stance.DualSwords, SwordItemType, SwordItemType),
        new WieldStance(Stance.Bow, BowItemType, EmptyHandItemType),
        new WieldStance(Stance.Firegun, EmptyHandItemType, FiregunItemType),
        new WieldStance(Stance.Dagger, EmptyHandItemType, DaggerItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, AxeItemType),
        new WieldStance(Stance.Sword, EmptyHandItemType, MetalPickaxeItemType),
    ];

    private readonly CharacterEntry _entry;
    private readonly ModelFactory _modelFactory;
    private readonly RigEntry? _rigEntry;
    private readonly ItemTable? _itemTable;
    private readonly PartLayout? _partLayout;
    private readonly bool _holdsItems;

    private CancellationTokenSource _loading = new CancellationTokenSource();

    private readonly Dictionary<int, Part> _parts = new Dictionary<int, Part>();

    private readonly Dictionary<int, RigidPart> _rigidParts = new Dictionary<int, RigidPart>();

    private IReadOnlyDictionary<uint, Transform3D> _rigidDummies = new Dictionary<uint, Transform3D>();

    private readonly Dictionary<int, HeldItem> _heldItems = new Dictionary<int, HeldItem>();

    private readonly HeldPose?[] _heldPoses = new HeldPose?[RightHandSlot + 1];

    private readonly Dictionary<int, HandItem> _handItems;

    private readonly Texture2D?[] _itemLights = new Texture2D?[RightHandSlot + 1];

    private CancellationTokenSource? _lookLoading;

    private RigBake? _bake;

    private BakedPlayback? _playback;

    private CharacterLook? _look;

    private IReadOnlyList<string?>? _partPaths;

    private Playing? _playing;

    private bool _isFight = true;

    private bool _isLoadPending;

    private bool _isHighlighted;

    private float _transparency;

    private float _fadeOpacity = 1f;

    private bool _castsShadow = true;

    private CharacterBody(CharacterEntry entry, ModelFactory modelFactory, RigEntry? rigEntry, ItemTable? itemTable,
        CharacterLook? look, IReadOnlyList<string?>? partPaths, bool holdsItems)
    {
        _entry = entry;
        _modelFactory = modelFactory;
        _rigEntry = rigEntry;
        _itemTable = itemTable;
        _look = look;
        _partPaths = partPaths;
        _holdsItems = holdsItems;
        _handItems = new[] { RightHandSlot, LeftHandSlot }.ToDictionary(slot => slot, slot => new HandItem(this, slot));

        if (partPaths != null)
        {
            // TODO: Read the dummies of a tower from its parts, as CCharacterModel::GetObjDummyRunTimeMatrix does.
            _partLayout = entry.Body.Kind == CharacterKind.Ship
                ? new PartLayout(ShipSlots.Driving, ShipSlots.ParentOf, dummyId => ShipSlots.DummySlotOf(dummyId))
                : new PartLayout(TowerSlots.Driving, TowerSlots.ParentOf, _ => null);
        }

        Root = new BodyRoot { Visible = false };
        Root.TreeExited += CancelLoading;
        Root.TreeEntered += ResumeLoading;
    }

    public event Action<int, string>? AnimationEvent;

    public event Action? Shown;

    public event Action? LookShown;

    public BodyRoot Root { get; }

    public bool IsShown { get; private set; }

    private Stance Stance => SelectStance(GetHeldItemType(LeftHandSlot), GetHeldItemType(RightHandSlot));

    public static CharacterBody Load(CharacterEntry entry, CharacterLook? look, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, bool holdsItems = true, bool usesMainThreadBudget = true)
    {
        var body = Create(entry, look, modelFactory, rigTable, itemTable, holdsItems);

        body.ShowWhenLoaded(usesMainThreadBudget);

        return body;
    }

    public static Task ImportFiles(CharacterEntry entry, CharacterLook? look, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, CancellationToken cancellationToken)
    {
        var body = Create(entry, look, modelFactory, rigTable, itemTable, holdsItems: true);
        var imports = Task.WhenAll(body.ImportFiles(look, body._partPaths, cancellationToken));

        body.Root.Free();

        return imports;
    }

    private static CharacterBody Create(CharacterEntry entry, CharacterLook? look, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, bool holdsItems)
    {
        var partPaths = entry.Body switch
        {
            ShipBody { PartPaths.Count: > 0 } ship => ToSlotList(ship.PartPaths),
            TowerBody { PartPaths.Count: > 0 } tower => ToSlotList(tower.PartPaths),
            _ => null,
        };

        return new CharacterBody(entry, modelFactory, FindRig(entry, rigTable), itemTable, look, partPaths,
            holdsItems);
    }

    public static CharacterBody LoadParts(CharacterEntry entry, IReadOnlyList<string?> partPaths,
        ModelFactory modelFactory, RigTable rigTable)
    {
        var body = new CharacterBody(entry, modelFactory, FindRig(entry, rigTable), null, null, partPaths, false);

        body.ShowWhenLoaded();

        return body;
    }

    public void ChangeLook(CharacterLook look)
    {
        _look = look;

        if (_entry.Body is PlayerBody)
        {
            ShowWhenLoaded();
        }
    }

    public void SwitchStance(bool isFight)
    {
        if (_isFight == isFight)
        {
            return;
        }

        _isFight = isFight;

        foreach (var (slot, held) in _heldItems)
        {
            Attach(slot, held);
        }
    }

    public bool CanPlay(int action)
    {
        return _rigEntry?.FindClip(action, Stance) != null;
    }

    public int CountEvents(int action, string name)
    {
        return _rigEntry?.FindAction(action, Stance)?.Events?.Count(animationEvent => animationEvent.Name == name)
               ?? 0;
    }

    public void PlayAction(int action, PlayMode mode, float blend = 0f, float speed = 1f, float duration = 0f,
        float minimumSpeed = 0f)
    {
        _playing = new Playing(action, mode, speed, duration, minimumSpeed);

        if (_rigEntry == null || _playback == null)
        {
            return;
        }

        var stance = Stance;

        if (_rigEntry.FindAction(action, stance) is not { } row || _rigEntry.FindClip(row) is not { } clip)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no clip for action {action} " +
                        $"in stance {stance} in rig {_rigEntry.Id}");

            return;
        }

        if ((_bake != null ? FindBakedClip(clip) : PlayAnimation(clip, blend, speed, duration, minimumSpeed))
            is { } played)
        {
            _playback.Play(row, played, mode == PlayMode.Loop, blend, ToSpeed(played, speed, duration, minimumSpeed),
                mode == PlayMode.LastFrame);
        }
    }

    public IEnumerable<uint> DummyIds => (_playback?.DummyIds ?? []).Concat(_rigidDummies.Keys);

    public IEnumerable<GeometryInstance3D> ListMeshes()
    {
        return Root.FindChildren("*", nameof(GeometryInstance3D), owned: false).Cast<GeometryInstance3D>();
    }

    public void SetHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;

        SetHighlight();
    }

    public void SetTransparency(float transparency)
    {
        _transparency = transparency;

        ApplyTransparency();
    }

    public void ChangeShadowCast(bool castsShadow)
    {
        _castsShadow = castsShadow;

        ApplyShadowCast();
    }

    public void SetFadeOpacity(float opacity)
    {
        _fadeOpacity = opacity;

        ApplyTransparency();
    }

    private void ApplyTransparency()
    {
        foreach (var mesh in ListMeshes())
        {
            mesh.Transparency = 1f - ((1f - _transparency) * _fadeOpacity);
        }
    }

    private void ApplyShadowCast()
    {
        var shadowCast = _castsShadow
            ? GeometryInstance3D.ShadowCastingSetting.On
            : GeometryInstance3D.ShadowCastingSetting.Off;

        foreach (var mesh in ListMeshes())
        {
            mesh.CastShadow = shadowCast;
        }
    }

    private void SetHighlight()
    {
        var highlight = _isHighlighted ? HighlightBrightness : Vector3.Zero;

        foreach (var mesh in ListMeshes())
        {
            mesh.SetInstanceShaderParameter(Highlight, highlight);
        }
    }

    public static void OwnMaterials(Node animatedRoot, IEnumerable<MeshInstance3D> instances)
    {
        var materialCopies = new Dictionary<Material, Material>();

        foreach (var instance in instances.Where(candidate => candidate.Mesh != null))
        {
            var mesh = (Mesh)instance.Mesh.Duplicate();

            for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
            {
                if (mesh.SurfaceGetMaterial(surface) is not { } material)
                {
                    continue;
                }

                if (!materialCopies.TryGetValue(material, out var copy))
                {
                    copy = (Material)material.Duplicate();
                    materialCopies[material] = copy;
                }

                mesh.SurfaceSetMaterial(surface, copy);
            }

            instance.Mesh = mesh;
        }

        foreach (var mixer in animatedRoot.FindChildren("*", nameof(AnimationMixer), owned: false)
                     .OfType<AnimationMixer>())
        {
            mixer.ClearCaches();
        }
    }

    public static void SetAmbientTint(MeshInstance3D instance, Vector3 tint)
    {
        if (instance.Mesh is not { } mesh)
        {
            return;
        }

        for (var surface = 0; surface < mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.SurfaceGetMaterial(surface) is ShaderMaterial material)
            {
                material.SetShaderParameter(AmbientTint, tint);
            }
        }
    }

    public IEnumerable<IFollowedItem> HandItems => _handItems.Values;

    public IFollowedItem GetHandItem(int slot)
    {
        return _handItems[slot];
    }

    public Transform3D GetBodyTransform()
    {
        return Root.CachedGlobalTransform;
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        return FindRootDummyTransform(dummyId) is { } found ? Root.CachedGlobalTransform * found : null;
    }

    public Vector3? FindDummyPosition(uint dummyId)
    {
        return FindRootDummyTransform(dummyId) is { } found ? Root.Transform * found.Origin : null;
    }

    public Transform3D? GetItemDummyTransform(int slot, uint itemDummyId)
    {
        return slot >= 0 && slot < _heldPoses.Length && _heldPoses[slot] is { } pose
               && pose.EffectDummies.TryGetValue(itemDummyId, out var itemDummy)
               && GetDummyTransform(pose.CharacterDummy) is { } dummy
            ? dummy * pose.FromDummy * itemDummy
            : null;
    }

    public bool IsHolding(int slot)
    {
        return slot >= 0 && slot < _heldPoses.Length && _heldPoses[slot] != null;
    }

    public void ShowParts(IReadOnlyList<string?> partPaths)
    {
        _partPaths = partPaths;

        ShowWhenLoaded();
    }

    private Transform3D? FindRootDummyTransform(uint dummyId)
    {
        return _playback?.GetDummyTransform(dummyId)
               ?? (_rigidDummies.TryGetValue(dummyId, out var rigid) ? rigid : null);
    }

    private void ShowRigidParts(IReadOnlyList<string?> partPaths)
    {
        if (_partLayout is not { } layout)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) is not built of parts and shows none");

            return;
        }

        var takenOff = new List<RigidPart>();
        var slotCount = Math.Max(partPaths.Count, _rigidParts.Count == 0 ? 0 : _rigidParts.Keys.Max() + 1);

        for (var slot = 0; slot < slotCount; slot++)
        {
            var modelPath = slot < partPaths.Count ? partPaths[slot] : null;

            if (_rigidParts.TryGetValue(slot, out var shown))
            {
                if (shown.ModelPath == modelPath)
                {
                    continue;
                }

                _rigidParts.Remove(slot);
                takenOff.Add(shown);
            }

            if (modelPath != null && LoadRigidPart(slot, modelPath, slot == layout.DrivingSlot) is { } part)
            {
                _rigidParts[slot] = part;
            }
        }

        PlaceRigidParts(layout);
        MeasureRigidDummies(layout);
        DriveWith(_rigidParts.TryGetValue(layout.DrivingSlot, out var driving) ? driving.Player : null);

        foreach (var part in takenOff)
        {
            part.Root.GetParent()?.RemoveChild(part.Root);
        }

        foreach (var part in takenOff)
        {
            part.Root.Free();
        }
    }

    private void CancelLoading()
    {
        _loading.Cancel();
    }

    private void ResumeLoading()
    {
        if (!_loading.IsCancellationRequested || !_isLoadPending)
        {
            return;
        }

        _loading.Dispose();
        _loading = new CancellationTokenSource();

        ShowWhenLoaded();
    }

    private async void ShowWhenLoaded(bool usesMainThreadBudget = true)
    {
        _isLoadPending = true;
        _lookLoading?.Cancel();
        _lookLoading?.Dispose();
        _lookLoading = CancellationTokenSource.CreateLinkedTokenSource(_loading.Token);

        var cancellationToken = _lookLoading.Token;

        try
        {
            if (usesMainThreadBudget)
            {
                // A body that is removed in the frame that adds it queues no work.
                await Task.Yield();

                cancellationToken.ThrowIfCancellationRequested();
            }

            await Task.WhenAll(ImportFiles(_look, _partPaths, cancellationToken));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception exception)
        {
            Log.Error($"the files of {_entry.Name} (type {_entry.Id}) broke while loading", exception);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (!usesMainThreadBudget)
        {
            Show();
        }
        else
        {
            _modelFactory.RunInMainThreadBudget(Show, cancellationToken);
        }
    }

    private IEnumerable<Task> ImportFiles(CharacterLook? look, IReadOnlyList<string?>? partPaths,
        CancellationToken cancellationToken)
    {
        return _entry.Body switch
        {
            _ when _partLayout is { } layout => partPaths!.Select((path, slot) => path == null
                ? Task.CompletedTask
                : slot == layout.DrivingSlot
                    ? _modelFactory.ImportCharacter(path, ImportLevel.Needed, cancellationToken)
                    : _modelFactory.Import(path, ImportLevel.Needed, cancellationToken)),
            PlayerBody player when _rigEntry is { SkeletonPath.Length: > 0 } rigEntry => ImportLook(rigEntry,
                look ?? ToDefaultLook(player), cancellationToken),
            CreatureBody { ModelPath.Length: > 0 } creature when _rigEntry != null =>
                [_modelFactory.BakeModel(_rigEntry, creature.ModelPath, ImportLevel.Needed, cancellationToken)],
            _ => [],
        };
    }

    private IEnumerable<Task> ImportLook(RigEntry rigEntry, CharacterLook look, CancellationToken cancellationToken)
    {
        var wornItems = Enumerable.Range(0, BodySlotCount).SelectMany(slot => ListWornItems(slot, look));
        EquippedItem[] heldItems = _holdsItems
            ? [SelectHeldItem(look, RightHandSlot), SelectHeldItem(look, LeftHandSlot)]
            : [];

        return FindModelPaths(wornItems)
            .Select(path => _modelFactory.ImportWornPart(rigEntry, path, ImportLevel.Needed, cancellationToken))
            .Concat(FindModelPaths(heldItems).Select(path =>
                _modelFactory.ImportBaked(path, rigEntry.SkeletonPath, ImportLevel.Needed, cancellationToken)))
            .Append(_modelFactory.BakeRig(rigEntry, ImportLevel.Needed, cancellationToken));
    }

    private IEnumerable<string> FindModelPaths(IEnumerable<EquippedItem> equippedItems)
    {
        return equippedItems
            .Select(equipped => _itemTable != null && _itemTable.TryGetById(equipped.ItemId, out var item)
                                                   && item.CanEquipAt(equipped.Slot)
                ? item.ModelPathFor(_entry.Body.RigId)
                : null)
            .OfType<string>()
            .Distinct();
    }

    private void Show()
    {
        _isLoadPending = false;

        if (IsShown)
        {
            ShowChangedLook();

            return;
        }

        if (!TryBuild())
        {
            ShowCapsule();
        }

        Root.Visible = true;
        IsShown = true;

        if (_playing is { } playing)
        {
            PlayAction(playing.Action, playing.Mode, 0f, playing.Speed, playing.Duration, playing.MinimumSpeed);
        }

        if (_isHighlighted)
        {
            SetHighlight();
        }

        if (!_castsShadow)
        {
            ApplyShadowCast();
        }

        ApplyTransparency();

        Shown?.Invoke();
    }

    private void ShowChangedLook()
    {
        if (_entry.Body is not PlayerBody)
        {
            ShowRigidParts(_partPaths!);
        }
        else if (_playback != null)
        {
            var stance = Stance;

            ShowLook(_look!);

            if (Stance != stance && _playing is { } playing && FindPlayed(playing.Action) is { } played)
            {
                _playback.Continue(played.Action, played.Clip);
            }
        }

        if (_isHighlighted)
        {
            SetHighlight();
        }

        if (!_castsShadow)
        {
            ApplyShadowCast();
        }

        ApplyTransparency();

        LookShown?.Invoke();
    }

    private bool TryBuild()
    {
        try
        {
            if (Build())
            {
                return true;
            }

            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no body that loads and stands as a capsule");
        }
        catch (Exception exception)
        {
            Log.Error($"the body of {_entry.Name} (type {_entry.Id}) broke while loading and stands as a capsule",
                exception);
        }

        return false;
    }

    private bool Build()
    {
        return _entry.Body switch
        {
            _ when _partLayout != null => BuildFromParts(_partPaths!),
            PlayerBody player when _rigEntry is { SkeletonPath.Length: > 0 } rigEntry => BuildFromBake(rigEntry,
                _look ?? ToDefaultLook(player)),
            CreatureBody { ModelPath.Length: > 0 } creature when _rigEntry != null =>
                BuildFromModel(creature.ModelPath),
            _ => false,
        };
    }

    private bool BuildFromBake(RigEntry rigEntry, CharacterLook look)
    {
        if (_modelFactory.FindRigBake(rigEntry) is not { } bake)
        {
            return false;
        }

        CreatePlayback(bake);
        ShowLook(look);

        return true;
    }

    private bool BuildFromModel(string modelPath)
    {
        if (_modelFactory.FindModelBake(modelPath) is not { } bake
            || _modelFactory.InstantiateBaked(modelPath, modelPath) is not { } model)
        {
            return false;
        }

        CreatePlayback(bake);
        ShowModel(model, bake, _playback!);

        return true;
    }

    private bool BuildFromParts(IReadOnlyList<string?> partPaths)
    {
        if (_rigEntry != null)
        {
            CreatePlayback(null);
        }

        ShowRigidParts(partPaths);

        return true;
    }

    private void CreatePlayback(RigBake? bake)
    {
        _bake = bake;
        _playback = new BakedPlayback(bake, Fire);
        Root.Playback = _playback;
    }

    private void ShowCapsule()
    {
        var height = _entry.Size.Height;
        var radius = Mathf.Min(_entry.Size.Radius, height / 2f);

        _bake = null;
        _playback = null;
        Root.Playback = null;
        _parts.Clear();
        _rigidParts.Clear();
        _rigidDummies = new Dictionary<uint, Transform3D>();
        _heldItems.Clear();

        foreach (var child in Root.GetChildren())
        {
            child.Free();
        }

        Root.AddChild(new MeshInstance3D
        {
            Name = CapsuleName,
            Mesh = new CapsuleMesh { Height = height, Radius = radius },
            Position = Vector3.Up * (height / 2f),
        });
    }

    private static RigEntry? FindRig(CharacterEntry entry, RigTable rigTable)
    {
        if (entry.Body == null)
        {
            return null;
        }

        if (rigTable.TryGetById(entry.Body.RigId, out var rig))
        {
            return rig;
        }

        Log.Warning($"{entry.Name} (type {entry.Id}) animates through rig {entry.Body.RigId}, " +
                    "which the rig table does not carry");

        return null;
    }

    private static TValue[] ToSlotList<TSlot, TValue>(IReadOnlyDictionary<TSlot, TValue> valuesBySlot)
        where TSlot : struct, Enum
    {
        var values = new TValue[valuesBySlot.Count == 0 ? 0 : valuesBySlot.Keys.Max(slot => Convert.ToInt32(slot)) + 1];

        foreach (var (slot, value) in valuesBySlot)
        {
            values[Convert.ToInt32(slot)] = value;
        }

        return values;
    }

    private static CharacterLook ToDefaultLook(PlayerBody player)
    {
        return new CharacterLook(0, ToSlotList(player.DefaultItemIds));
    }

    private static int GetEquipmentAt(CharacterLook look, int slot)
    {
        return slot < look.EquipmentIds.Count ? look.EquipmentIds[slot] : 0;
    }

    private static Stance SelectStance(int leftHandItemType, int rightHandItemType)
    {
        var index = Array.FindIndex(WieldStances,
            wieldStance => wieldStance.Matches(leftHandItemType, rightHandItemType));

        return index >= 0 ? WieldStances[index].Stance : Stance.Fists;
    }

    private static IReadOnlyList<MeshInstance3D> FindPartMeshes(Node model)
    {
        return model.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh.GetParent() is not MeshInstance3D)
            .ToList();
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

    private static void SetBoneFrames(MeshInstance3D mesh, Texture2D boneFrames)
    {
        for (var surface = 0; surface < mesh.Mesh.GetSurfaceCount(); surface++)
        {
            if (mesh.Mesh.SurfaceGetMaterial(surface) is ShaderMaterial material
                && material.GetShaderParameter(ModelShaderBuilder.BoneFrames).As<Texture2D>() != boneFrames)
            {
                material.SetShaderParameter(ModelShaderBuilder.BoneFrames, boneFrames);
            }
        }
    }

    private static void SetRigidRows(MeshInstance3D mesh, Transform3D fromBind)
    {
        var basis = fromBind.Basis;
        var origin = fromBind.Origin;

        mesh.SetInstanceShaderParameter(RigidRows[0], new Vector4(basis.Row0.X, basis.Row0.Y, basis.Row0.Z, origin.X));
        mesh.SetInstanceShaderParameter(RigidRows[1], new Vector4(basis.Row1.X, basis.Row1.Y, basis.Row1.Z, origin.Y));
        mesh.SetInstanceShaderParameter(RigidRows[2], new Vector4(basis.Row2.X, basis.Row2.Y, basis.Row2.Z, origin.Z));
    }

    private static void SkinFromBake(MeshInstance3D mesh, RigBake bake, BakedPlayback playback)
    {
        mesh.Skin = null;
        mesh.Skeleton = NoSkeleton;
        mesh.CustomAabb = bake.MeasureSkinnedBounds(mesh.GetAabb());

        SetBoneFrames(mesh, bake.Texture);
        playback.Add(mesh);
    }

    private bool WearMesh(MeshInstance3D mesh, string modelPath, RigEntry rigEntry, RigBake rigBake,
        BakedPlayback playback)
    {
        if (mesh.Skin is not { } skin || _modelFactory.FindRigBake(rigEntry, skin) is not { } skinBake)
        {
            Log.Warning($"{mesh.Name} of the part {modelPath} on {_entry.Name} (type {_entry.Id}) has no skin " +
                        $"that rig {rigEntry.Id} bakes and does not show");

            return false;
        }

        mesh.GetParent().RemoveChild(mesh);
        mesh.Owner = null;
        mesh.Transform = rigBake.SkeletonTransform * mesh.Transform;

        SkinFromBake(mesh, skinBake, playback);
        Root.AddChild(mesh);

        return true;
    }

    private void ShowModel(Node3D model, RigBake bake, BakedPlayback playback)
    {
        if (model.GetNodeOrNull<Skeleton3D>(SkeletonName) is { } skeleton)
        {
            foreach (var mesh in skeleton.GetChildren().OfType<MeshInstance3D>())
            {
                SkinFromBake(mesh, bake, playback);
            }

            foreach (var attachment in skeleton.GetChildren().OfType<BoneAttachment3D>())
            {
                attachment.Free();
            }

            skeleton.ReplaceBy(new Node3D { Name = skeleton.Name, Transform = skeleton.Transform });
            skeleton.Free();
        }

        model.GetNodeOrNull(TopAnimationExtension.AnimationPlayerName)?.Free();
        Root.AddChild(model);
    }

    private void ShowLook(CharacterLook look)
    {
        for (var slot = 0; slot < BodySlotCount; slot++)
        {
            WearSlot(slot, look);
        }

        if (!_holdsItems)
        {
            return;
        }

        HoldSlot(RightHandSlot, look);
        HoldSlot(LeftHandSlot, look);
    }

    private void WearSlot(int slot, CharacterLook look)
    {
        if (!ListWornItems(slot, look).Any(equipped => TryWear(slot, equipped.ItemId, equipped.Slot)))
        {
            TakeOff(slot);
        }
    }

    private IEnumerable<EquippedItem> ListWornItems(int slot, CharacterLook look)
    {
        var apparelSlot = slot + ApparelSlotOffset;

        yield return new EquippedItem(GetEquipmentAt(look, apparelSlot), apparelSlot);
        yield return new EquippedItem(GetEquipmentAt(look, slot), slot);

        if (slot == HeadSlot)
        {
            yield return new EquippedItem(look.HairId, slot);
        }

        yield return new EquippedItem(GetDefaultItemAt(slot), slot);
    }

    private bool TryWear(int partSlot, int itemId, int itemSlot)
    {
        return FindItem(itemId) is { } item
               && FindModelPath(item, itemSlot) is { } modelPath
               && Wear(partSlot, modelPath);
    }

    public int GetHeldItemId(CharacterLook look, int slot)
    {
        return SelectHeldItem(look, slot).ItemId;
    }

    private void HoldSlot(int slot, CharacterLook look)
    {
        var shown = SelectHeldItem(look, slot);

        if (FindItem(GetEquipmentAt(look, slot)) is { } item
            && FindItem(shown.ItemId) is { } shownItem
            && FindModelPath(shownItem, shown.Slot) is { } modelPath
            && Hold(slot, modelPath, item.TypeId))
        {
            return;
        }

        Release(slot);
    }

    private EquippedItem SelectHeldItem(CharacterLook look, int slot)
    {
        var itemId = GetEquipmentAt(look, slot);

        return _itemTable != null && _itemTable.TryGetById(itemId, out var item)
                                  && SelectApparelSlot(item.TypeId, slot) is { } apparelSlot
                                  && GetEquipmentAt(look, apparelSlot) is var apparelId and not 0
            ? new EquippedItem(apparelId, apparelSlot)
            : new EquippedItem(itemId, slot);
    }

    private static int? SelectApparelSlot(int itemType, int slot)
    {
        if (itemType == SwordItemType && slot == LeftHandSlot)
        {
            return (int)EquipmentSlot.OffHandSwordApparel;
        }

        return ApparelSlots.TryGetValue(itemType, out var apparelSlot) ? apparelSlot : null;
    }

    private int GetHeldItemType(int slot)
    {
        return _heldItems.TryGetValue(slot, out var held) ? held.ItemType : EmptyHandItemType;
    }

    private PlayedClip? FindPlayed(int action)
    {
        return _rigEntry?.FindAction(action, Stance) is { } row
               && _rigEntry.FindClip(row) is { } clip
               && FindBakedClip(clip) is { } baked
            ? new PlayedClip(row, baked)
            : null;
    }

    private BakedClip? FindBakedClip(RigClip clip)
    {
        if (_bake != null && _bake.Clips.TryGetValue(clip.Name, out var baked))
        {
            return baked;
        }

        Log.Warning($"{_entry.Name} (type {_entry.Id}) has no baked clip {clip.Name} in rig {_rigEntry?.Id}");

        return null;
    }

    private static float ToSpeed(BakedClip clip, float speed, float duration, float minimumSpeed)
    {
        return duration > 0f ? Mathf.Max(clip.Length / duration, minimumSpeed) : speed;
    }

    private BakedClip? PlayAnimation(RigClip clip, float blend, float speed, float duration, float minimumSpeed)
    {
        if (_playback?.AnimationPlayer is not { } player)
        {
            return null;
        }

        var animation = clip.Animation ?? clip.Name;

        if (!player.HasAnimation(animation))
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no animation {animation} in its driving part");

            return null;
        }

        var played = new BakedClip(0, 1, (float)player.GetAnimation(animation).Length);

        player.Play(animation, blend, ToSpeed(played, speed, duration, minimumSpeed));

        return played;
    }

    private int GetDefaultItemAt(int slot)
    {
        return _entry.Body is PlayerBody player ? player.DefaultItemIds.GetValueOrDefault((EquipmentSlot)slot) : 0;
    }

    private ItemEntry? FindItem(int itemId)
    {
        if (itemId == 0 || _itemTable == null)
        {
            return null;
        }

        if (!_itemTable.TryGetById(itemId, out var item))
        {
            Log.Info($"{_entry.Name} (type {_entry.Id}) shows item {itemId}, which the item table does not carry");

            return null;
        }

        return item;
    }

    private string? FindModelPath(ItemEntry item, int slot)
    {
        if (!item.CanEquipAt(slot))
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) shows item {item.Id} at slot {slot}, " +
                        $"which is not one of its equip slots");

            return null;
        }

        var modelPath = item.ModelPathFor(_entry.Body.RigId);

        if (modelPath == null)
        {
            Log.Info($"{_entry.Name} (type {_entry.Id}) shows item {item.Id}, " +
                     $"which has no model for rig {_entry.Body.RigId}");
        }

        return modelPath;
    }

    private bool Wear(int slot, string modelPath)
    {
        if (_bake == null || _playback == null || _rigEntry == null)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no rig and cannot wear {modelPath}");

            return false;
        }

        if (_parts.TryGetValue(slot, out var worn) && worn.ModelPath == modelPath)
        {
            return true;
        }

        if (_modelFactory.InstantiateBaked(modelPath, _rigEntry.SkeletonPath) is not { } model)
        {
            Log.Warning($"the part {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) did not load");

            return false;
        }

        TakeOff(slot);

        var meshes = FindPartMeshes(model)
            .Where(mesh => WearMesh(mesh, modelPath, _rigEntry, _bake, _playback))
            .ToList();

        model.Free();

        _parts[slot] = new Part(modelPath, meshes);

        return true;
    }

    private void TakeOff(int slot)
    {
        if (!_parts.Remove(slot, out var part))
        {
            return;
        }

        foreach (var mesh in part.Meshes)
        {
            _playback?.Remove(mesh);
            mesh.GetParent().RemoveChild(mesh);
            mesh.Free();
        }
    }

    private bool Hold(int slot, string modelPath, int itemType)
    {
        if (_heldItems.TryGetValue(slot, out var shown) && shown.ModelPath == modelPath)
        {
            if (shown.ItemType != itemType)
            {
                _heldItems[slot] = shown with { ItemType = itemType };
                Attach(slot, _heldItems[slot]);
            }

            return true;
        }

        if (_bake == null || _playback == null || _rigEntry == null)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no rig and cannot hold {modelPath}");

            return false;
        }

        if (_modelFactory.InstantiateBaked(modelPath, _rigEntry.SkeletonPath) is not { } model)
        {
            Log.Warning($"the held item {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) " +
                        "did not load");

            return false;
        }

        Release(slot);

        var itemDummies = new Dictionary<uint, Transform3D>();

        foreach (var itemDummy in new[] { GripDummy, BackHangDummy })
        {
            if (model.GetNodeOrNull<Node3D>(Naming.Dummy(itemDummy)) is { } node)
            {
                itemDummies[itemDummy] = node.Transform;
            }
        }

        var effectDummies = new Dictionary<uint, Transform3D>();

        foreach (var node in model.FindChildren(DummyPattern, owned: false).OfType<Node3D>())
        {
            if (Naming.TryParseDummy(node.Name, out var itemDummy))
            {
                effectDummies[itemDummy] = MeasureRelative(node, model);
            }
        }

        var meshes = model.FindChildren("*", nameof(MeshInstance3D), owned: false).Cast<MeshInstance3D>().ToList();
        var fromModel = meshes.Select(mesh => MeasureRelative(mesh, model)).ToList();

        foreach (var mesh in meshes)
        {
            mesh.Transform = MeasureRelative(mesh.GetParent<Node3D>(), model).AffineInverse();
            SetBoneFrames(mesh, _bake.Texture);
            _playback.Add(mesh);
        }

        foreach (var node in model.FindChildren(DummyPattern, owned: false))
        {
            node.Free();
        }

        model.GetNodeOrNull(TopAnimationExtension.AnimationPlayerName)?.Free();
        model.Transform = _bake.SkeletonTransform;
        Root.AddChild(model);

        _heldItems[slot] = new HeldItem(modelPath, itemType, model, meshes, fromModel, itemDummies, effectDummies,
            meshes.Where(IsLightMesh).ToList());

        if (!Attach(slot, _heldItems[slot]))
        {
            Release(slot);

            return false;
        }

        ShowLight(slot, _heldItems[slot]);

        return true;
    }

    public void ShowItemLight(int slot, Texture2D? texture)
    {
        if (slot < 0 || slot >= _itemLights.Length || _itemLights[slot] == texture)
        {
            return;
        }

        _itemLights[slot] = texture;

        if (_heldItems.TryGetValue(slot, out var held))
        {
            ShowLight(slot, held);
        }
    }

    private static bool IsLightMesh(MeshInstance3D mesh)
    {
        return mesh.Mesh is { } shape && shape.GetSurfaceCount() == 1
                                      && shape.SurfaceGetMaterial(0) is { } material
                                      && material.GetMeta(TopMaterialExtension.MaterialIndexMeta, -1).AsInt32()
                                      == LightMaterialIndex;
    }

    private void ShowLight(int slot, HeldItem held)
    {
        var texture = _itemLights[slot];

        foreach (var mesh in held.LightMeshes)
        {
            var light = texture != null ? CreateLight(mesh, texture) : null;

            mesh.Visible = light != null;
            mesh.Layers = RenderLayers.Effects;
            mesh.SetSurfaceOverrideMaterial(0, light);
        }
    }

    private static ShaderMaterial? CreateLight(MeshInstance3D mesh, Texture2D texture)
    {
        if (mesh.Mesh.SurfaceGetMaterial(0) is not ShaderMaterial layer
            || ModelShaderBuilder.ResolveLightShader(layer.Shader) is not { } shader)
        {
            return null;
        }

        var light = (ShaderMaterial)layer.Duplicate();

        light.Shader = shader;
        light.SetShaderParameter(BaseMap, texture);
        light.SetShaderParameter(UvOffset, Vector2.Zero);
        light.SetShaderParameter(UvScrollStart, (float)AnimationClock.Now);

        return light;
    }

    private bool Attach(int slot, HeldItem held)
    {
        var attachment = SelectAttachment(slot, held.ItemType);

        if (_bake == null || !_bake.Dummies.TryGetValue(attachment.CharacterDummy, out var dummy))
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no {Naming.Dummy(attachment.CharacterDummy)} " +
                        $"to hold {held.ModelPath}");

            return false;
        }

        var fromDummy = held.ItemDummies.TryGetValue(attachment.ItemDummy, out var itemDummy)
            ? itemDummy.Inverse()
            : Transform3D.Identity;

        for (var index = 0; index < held.Meshes.Count; index++)
        {
            var mesh = held.Meshes[index];

            mesh.CustomAabb = _bake.MeasureRigidBounds(dummy.BoneOffset * fromDummy * held.FromModel[index],
                mesh.GetAabb());
            mesh.SetInstanceShaderParameter(RigidBind, dummy.Bind);
            SetRigidRows(mesh, dummy.BindOffset * fromDummy * held.FromModel[index]);
        }

        _heldPoses[slot] = new HeldPose(attachment.CharacterDummy, fromDummy, held.EffectDummies);

        return true;
    }

    private Attachment SelectAttachment(int slot, int itemType)
    {
        var backDummies = slot == LeftHandSlot ? LeftHandBackDummies : RightHandBackDummies;

        return !_isFight && backDummies.TryGetValue(itemType, out var backDummy)
            ? new Attachment(backDummy, BackHangDummy)
            : new Attachment((uint)slot, GripDummy);
    }

    private void Release(int slot)
    {
        if (!_heldItems.Remove(slot, out var held))
        {
            return;
        }

        _heldPoses[slot] = null;

        foreach (var mesh in held.Meshes)
        {
            _playback?.Remove(mesh);
        }

        held.Model.GetParent().RemoveChild(held.Model);
        held.Model.Free();
    }

    private void DriveWith(AnimationPlayer? player)
    {
        if (_playback == null || _playback.AnimationPlayer == player)
        {
            return;
        }

        _playback.AnimationPlayer = player;

        if (player != null)
        {
            player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        }

        if (_playing is { } playing)
        {
            PlayAction(playing.Action, playing.Mode, 0f, playing.Speed, playing.Duration, playing.MinimumSpeed);
        }
    }

    private RigidPart? LoadRigidPart(int slot, string modelPath, bool isDriving)
    {
        if ((isDriving ? _modelFactory.InstantiateCharacter(modelPath) : _modelFactory.Instantiate(modelPath))
            is not { } root)
        {
            Log.Warning($"the part {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) did not load");

            return null;
        }

        var node = root.GetChildren().OfType<Node3D>().FirstOrDefault(child => Naming.IsGeometry(child.Name)) ?? root;
        var player = root.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName);
        var dummies = new Dictionary<uint, Node3D>();

        foreach (var dummy in root.FindChildren(DummyPattern, owned: false).OfType<Node3D>())
        {
            if (Naming.TryParseDummy(dummy.Name, out var dummyId))
            {
                dummies[dummyId] = dummy;
            }
        }

        return new RigidPart(modelPath, root, node, player, dummies);
    }

    private void MeasureRigidDummies(PartLayout layout)
    {
        var measured = new Dictionary<uint, Transform3D>();

        foreach (var dummyId in _rigidParts.Values.SelectMany(part => part.Dummies.Keys).Distinct())
        {
            if (layout.DummySlotOf(dummyId) is { } slot
                && (_rigidParts.GetValueOrDefault(slot) ?? _rigidParts.GetValueOrDefault(layout.DrivingSlot))
                is { } part
                && part.Dummies.TryGetValue(dummyId, out var dummy))
            {
                measured[dummyId] = MeasureRelative(dummy, Root);
            }
        }

        _rigidDummies = measured;
    }

    private void PlaceRigidParts(PartLayout layout)
    {
        foreach (var (slot, part) in _rigidParts)
        {
            var parent = layout.ParentSlotOf(slot) is { } parentSlot
                         && _rigidParts.TryGetValue(parentSlot, out var parentPart)
                ? parentPart.Node
                : Root;

            if (part.Root.GetParent() == parent)
            {
                continue;
            }

            part.Root.GetParent()?.RemoveChild(part.Root);
            parent.AddChild(part.Root);
        }
    }

    private void Fire(RigAction action, string name)
    {
        AnimationEvent?.Invoke(action.Id, name);
    }

    private class HandItem(CharacterBody body, int slot) : IFollowedItem
    {
        public Transform3D GetBodyTransform()
        {
            return body.GetBodyTransform();
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return body.GetItemDummyTransform(slot, dummyId);
        }
    }

    private readonly record struct WieldStance(Stance Stance, int LeftHandItemType, int RightHandItemType)
    {
        public bool Matches(int leftHandItemType, int rightHandItemType)
        {
            return LeftHandItemType == leftHandItemType && RightHandItemType == rightHandItemType;
        }
    }

    private record EquippedItem(int ItemId, int Slot);

    private record Part(string ModelPath, IReadOnlyList<MeshInstance3D> Meshes);

    private record HeldItem(
        string ModelPath,
        int ItemType,
        Node3D Model,
        IReadOnlyList<MeshInstance3D> Meshes,
        IReadOnlyList<Transform3D> FromModel,
        IReadOnlyDictionary<uint, Transform3D> ItemDummies,
        IReadOnlyDictionary<uint, Transform3D> EffectDummies,
        IReadOnlyList<MeshInstance3D> LightMeshes);

    private record PlayedClip(RigAction Action, BakedClip Clip);

    private record Playing(int Action, PlayMode Mode, float Speed, float Duration, float MinimumSpeed);

    private record Attachment(uint CharacterDummy, uint ItemDummy);

    private record HeldPose(
        uint CharacterDummy,
        Transform3D FromDummy,
        IReadOnlyDictionary<uint, Transform3D> EffectDummies);

    private record PartLayout(int DrivingSlot, Func<int, int?> ParentSlotOf, Func<uint, int?> DummySlotOf);

    private record RigidPart(string ModelPath, Node3D Root, Node3D Node, AnimationPlayer? Player,
        IReadOnlyDictionary<uint, Node3D> Dummies);
}
