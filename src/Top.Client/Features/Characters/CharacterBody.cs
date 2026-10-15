using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Models.Gltf;
using Top.Contracts;
using Top.Contracts.Assets.Models;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Logging;

namespace Top.Client.Features.Characters;

public class CharacterBody
{
    private const string SkeletonName = "Skeleton3D";

    private const string CapsuleName = "Capsule";

    private const string ClipLibraryName = "clips";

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

    private static readonly NodePath ParentSkeleton = "..";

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
    private readonly string? _contentPath;
    private readonly ModelFactory _modelFactory;
    private readonly RigEntry? _rigEntry;
    private readonly ItemTable? _itemTable;
    private readonly Rig? _rig;
    private readonly PartLayout? _partLayout;
    private readonly bool _holdsItems;

    private readonly AnimationLibrary _clips = new AnimationLibrary();

    private readonly Dictionary<int, Part> _parts = new Dictionary<int, Part>();

    private readonly Dictionary<int, RigidPart> _rigidParts = new Dictionary<int, RigidPart>();

    private readonly Dictionary<int, HeldItem> _heldItems = new Dictionary<int, HeldItem>();

    private readonly List<int> _preloadedActions = new List<int>();

    private AnimationPlayer? _animationPlayer;

    private (int Action, PlayMode Mode, float Speed)? _playing;

    private RigAction? _action;

    private RigClip? _clip;

    private string? _animationName;

    private PlayMode _mode;

    private float _speed = 1f;

    private bool _isFight = true;

    private double _position;

    private CharacterBody(Node3D root, CharacterEntry entry, string? contentPath, ModelFactory modelFactory,
        RigEntry? rigEntry, ItemTable? itemTable, Rig? rig, PartLayout? partLayout, bool holdsItems)
    {
        Root = root;
        _entry = entry;
        _contentPath = contentPath;
        _modelFactory = modelFactory;
        _rigEntry = rigEntry;
        _itemTable = itemTable;
        _rig = rig;
        _partLayout = partLayout;
        _holdsItems = holdsItems;
    }

    public event Action<int, string>? AnimationEvent;

    public Node3D Root { get; }

    private Stance Stance => SelectStance(GetHeldItemType(LeftHandSlot), GetHeldItemType(RightHandSlot));

    public static CharacterBody Load(CharacterEntry entry, CharacterLook? look, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, bool holdsItems = true)
    {
        var rigEntry = FindRig(entry, rigTable);

        return LoadOrCreateCapsule(entry, modelFactory,
            () => LoadBody(entry, look, modelFactory, rigEntry, itemTable, holdsItems));
    }

    public static CharacterBody LoadParts(CharacterEntry entry, IReadOnlyList<string?> partPaths,
        ModelFactory modelFactory, RigTable rigTable)
    {
        var rigEntry = FindRig(entry, rigTable);

        return LoadOrCreateCapsule(entry, modelFactory, () => FromParts(entry, partPaths, modelFactory, rigEntry));
    }

    public void ChangeLook(CharacterLook look)
    {
        if (_rig == null)
        {
            return;
        }

        var stance = Stance;

        ShowLook(look);

        if (Stance == stance)
        {
            return;
        }

        LoadClips(_preloadedActions);

        if (_playing is { } playing)
        {
            PlayAction(playing.Action, playing.Mode, speed: playing.Speed);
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

    public void PlayAction(int action, PlayMode mode, float blend = 0f, float speed = 1f)
    {
        if (_rigEntry == null)
        {
            return;
        }

        _playing = (action, mode, speed);

        var stance = Stance;

        if (_rigEntry.FindAction(action, stance) is not { } row || _rigEntry.FindClip(row) is not { } clip)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no clip for action {action} " +
                        $"in stance {stance} in rig {_rigEntry.Id}");

            return;
        }

        Play(row, clip, mode, blend, speed);
    }

    public void PreloadActions(params int[] actions)
    {
        foreach (var action in actions)
        {
            if (!_preloadedActions.Contains(action))
            {
                _preloadedActions.Add(action);
            }
        }

        LoadClips(actions);
    }

    public void ShowParts(IReadOnlyList<string?> partPaths)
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

    private static CharacterBody LoadOrCreateCapsule(CharacterEntry entry, ModelFactory modelFactory,
        Func<CharacterBody?> load)
    {
        try
        {
            if (load() is { } body)
            {
                return body;
            }

            Log.Warning($"{entry.Name} (type {entry.Id}) has no body that loads and stands as a capsule");
        }
        catch (Exception exception)
        {
            Log.Error($"the body of {entry.Name} (type {entry.Id}) broke while loading and stands as a capsule",
                exception);
        }

        return CreateCapsule(entry, modelFactory);
    }

    private static CharacterBody? LoadBody(CharacterEntry entry, CharacterLook? look, ModelFactory modelFactory,
        RigEntry? rigEntry, ItemTable itemTable, bool holdsItems)
    {
        return entry.Body switch
        {
            PlayerBody player when rigEntry is { SkeletonPath.Length: > 0 } => FromRig(entry,
                look ?? new CharacterLook(0, ToSlotList(player.DefaultItemIds)), modelFactory, rigEntry, itemTable,
                holdsItems),
            CreatureBody { ModelPath.Length: > 0 } creature => FromModel(entry, creature.ModelPath,
                modelFactory, rigEntry),
            BoatBody { PartPaths.Count: > 0 } boat => FromParts(entry, ToSlotList(boat.PartPaths), modelFactory,
                rigEntry),
            TowerBody { PartPaths.Count: > 0 } tower => FromParts(entry, ToSlotList(tower.PartPaths),
                modelFactory, rigEntry),
            _ => null,
        };
    }

    private static CharacterBody? FromRig(CharacterEntry entry, CharacterLook look, ModelFactory modelFactory,
        RigEntry rigEntry, ItemTable itemTable, bool holdsItems)
    {
        if (modelFactory.InstantiateRig(rigEntry.SkeletonPath) is not { } instance)
        {
            return null;
        }

        if (instance.Root.GetNodeOrNull<Skeleton3D>(SkeletonName) is not { } skeleton)
        {
            Log.Error($"the rig {rigEntry.SkeletonPath} of {entry.Name} (type {entry.Id}) " +
                      $"has no {SkeletonName} under its root");

            instance.Root.Free();

            return null;
        }

        var body = new CharacterBody(instance.Root, entry, rigEntry.SkeletonPath, modelFactory, rigEntry, itemTable,
            new Rig(skeleton, instance.Skin), null, holdsItems).DriveWithRootPlayer();

        body.ShowLook(look);

        return body;
    }

    private static CharacterBody? FromModel(CharacterEntry entry, string modelPath, ModelFactory modelFactory,
        RigEntry? rigEntry)
    {
        return modelFactory.InstantiateCharacter(modelPath) is { } model
            ? new CharacterBody(model, entry, modelPath, modelFactory, rigEntry, null, null, null, false)
                .DriveWithRootPlayer()
            : null;
    }

    private static CharacterBody FromParts(CharacterEntry entry, IReadOnlyList<string?> partPaths,
        ModelFactory modelFactory, RigEntry? rigEntry)
    {
        var partLayout = entry.Body.Kind == CharacterKind.Boat
            ? new PartLayout(BoatSlots.Driving, BoatSlots.ParentOf)
            : new PartLayout(TowerSlots.Driving, TowerSlots.ParentOf);
        var body = new CharacterBody(new Node3D(), entry, null, modelFactory, rigEntry, null, null, partLayout, false);

        body.ShowParts(partPaths);

        return body;
    }

    private static CharacterBody CreateCapsule(CharacterEntry entry, ModelFactory modelFactory)
    {
        var height = entry.Size.Height;
        var radius = Mathf.Min(entry.Size.Radius, height / 2f);
        var root = new Node3D();

        root.AddChild(new MeshInstance3D
        {
            Name = CapsuleName,
            Mesh = new CapsuleMesh { Height = height, Radius = radius },
            Position = Vector3.Up * (height / 2f),
        });

        return new CharacterBody(root, entry, null, modelFactory, null, null, null, null, false);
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

    private static int GetEquipmentAt(CharacterLook look, int slot)
    {
        return slot < look.EquipmentIds.Count ? look.EquipmentIds[slot] : 0;
    }

    private static Stance SelectStance(int leftHandItemType, int rightHandItemType)
    {
        var index = Array.FindIndex(WieldStances, wieldStance => wieldStance.Matches(leftHandItemType, rightHandItemType));

        return index >= 0 ? WieldStances[index].Stance : Stance.Fists;
    }

    private static AnimationPlayer AddAnimationPlayer(Node3D root)
    {
        var player = new AnimationPlayer { Name = TopAnimationExtension.AnimationPlayerName };

        root.AddChild(player);

        return player;
    }

    private static void PlayOverAndOver(AnimationPlayer player)
    {
        if (player.GetAnimationList() is not [var animationName, ..])
        {
            return;
        }

        player.AnimationFinished += finished => player.Play(finished);
        player.Play(animationName);
    }

    private static IReadOnlyList<MeshInstance3D> FindPartMeshes(Node model)
    {
        return model.FindChildren("*", nameof(MeshInstance3D), owned: false)
            .Cast<MeshInstance3D>()
            .Where(mesh => mesh.GetParent() is not MeshInstance3D)
            .ToList();
    }

    private static void BindToSkeleton(MeshInstance3D mesh, Rig rig)
    {
        mesh.GetParent().RemoveChild(mesh);
        mesh.Owner = null;

        if (mesh.Skin != null && HasSameBinds(mesh.Skin, rig.Skin))
        {
            mesh.Skin = rig.Skin;
        }

        rig.Skeleton.AddChild(mesh);
        mesh.Skeleton = ParentSkeleton;
    }

    private static bool HasSameBinds(Skin partSkin, Skin rigSkin)
    {
        if (partSkin.GetBindCount() != rigSkin.GetBindCount())
        {
            return false;
        }

        for (var bind = 0; bind < rigSkin.GetBindCount(); bind++)
        {
            if (partSkin.GetBindName(bind) != rigSkin.GetBindName(bind)
                || !partSkin.GetBindPose(bind).IsEqualApprox(rigSkin.GetBindPose(bind)))
            {
                return false;
            }
        }

        return true;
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

        HoldSlot(RightHandSlot, GetEquipmentAt(look, RightHandSlot));
        HoldSlot(LeftHandSlot, GetEquipmentAt(look, LeftHandSlot));
    }

    private void WearSlot(int slot, CharacterLook look)
    {
        var apparelSlot = slot + ApparelSlotOffset;

        if (TryWear(slot, GetEquipmentAt(look, apparelSlot), apparelSlot)
            || TryWear(slot, GetEquipmentAt(look, slot), slot)
            || (slot == HeadSlot && TryWear(slot, look.HairId, slot))
            || TryWear(slot, GetDefaultItemAt(slot), slot))
        {
            return;
        }

        TakeOff(slot);
    }

    private bool TryWear(int partSlot, int itemId, int itemSlot)
    {
        return FindItem(itemId) is { } item
               && FindModelPath(item, itemSlot) is { } modelPath
               && Wear(partSlot, modelPath);
    }

    private void HoldSlot(int slot, int itemId)
    {
        if (FindItem(itemId) is { } item
            && FindModelPath(item, slot) is { } modelPath
            && Hold(slot, modelPath, item.TypeId))
        {
            return;
        }

        Release(slot);
    }

    private int GetHeldItemType(int slot)
    {
        return _heldItems.TryGetValue(slot, out var held) ? held.ItemType : EmptyHandItemType;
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
        if (_rig == null)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no rig and cannot wear {modelPath}");

            return false;
        }

        if (_parts.TryGetValue(slot, out var worn) && worn.ModelPath == modelPath)
        {
            return true;
        }

        if (_modelFactory.InstantiateCharacter(modelPath) is not { } model)
        {
            Log.Warning($"the part {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) did not load");

            return false;
        }

        TakeOff(slot);

        var meshes = FindPartMeshes(model);

        foreach (var mesh in meshes)
        {
            BindToSkeleton(mesh, _rig);
        }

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

        if (_modelFactory.Instantiate(modelPath) is not { } model)
        {
            Log.Warning($"the held item {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) " +
                        "did not load");

            return false;
        }

        Release(slot);

        var held = new HeldItem(modelPath, itemType, model);

        if (!Attach(slot, held))
        {
            model.Free();

            return false;
        }

        _heldItems[slot] = held;

        return true;
    }

    private bool Attach(int slot, HeldItem held)
    {
        var attachment = SelectAttachment(slot, held.ItemType);
        var dummyName = Naming.Dummy(attachment.CharacterDummy);

        if (Root.FindChild(dummyName, recursive: true, owned: false) is not Node3D dummy)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no {dummyName} to hold {held.ModelPath}");

            return false;
        }

        held.Model.GetParent()?.RemoveChild(held.Model);
        held.Model.Transform = held.Model.GetNodeOrNull<Node3D>(Naming.Dummy(attachment.ItemDummy)) is { } itemDummy
            ? itemDummy.Transform.AffineInverse()
            : Transform3D.Identity;
        dummy.AddChild(held.Model);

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

        held.Model.GetParent().RemoveChild(held.Model);
        held.Model.Free();
    }

    private void LoadClips(IEnumerable<int> actions)
    {
        if (_rigEntry == null)
        {
            return;
        }

        var stance = Stance;

        foreach (var action in actions)
        {
            if (_rigEntry.FindClip(action, stance) is { } clip)
            {
                AddAnimation(clip);
            }
        }
    }

    private void Play(RigAction action, RigClip clip, PlayMode mode, float blend, float speed)
    {
        if (_animationPlayer == null)
        {
            _action = action;
            _clip = clip;
            _animationName = null;
            _mode = mode;
            _speed = speed;

            return;
        }

        if (AddAnimation(clip) is not { } animationName)
        {
            return;
        }

        var isContinued = _action?.Id == action.Id
                          && _animationName == animationName
                          && _animationPlayer.IsPlaying();
        var isSpeedChanged = speed != _speed;

        _action = action;
        _clip = clip;
        _animationName = animationName;
        _mode = mode;
        _speed = speed;

        if (isContinued)
        {
            if (isSpeedChanged)
            {
                _animationPlayer.Play(animationName, customBlend: 0, customSpeed: speed);
            }

            return;
        }

        _animationPlayer.Play(animationName, blend, speed);
        _position = 0;
        _animationPlayer.Seek(0, update: true);
        Fire(action, Top.Contracts.Tables.Rigs.AnimationEvent.Begin);
    }

    private CharacterBody DriveWithRootPlayer()
    {
        DriveWith(Root.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName)
                  ?? AddAnimationPlayer(Root));

        return this;
    }

    private void DriveWith(AnimationPlayer? player)
    {
        if (player == _animationPlayer)
        {
            return;
        }

        if (_animationPlayer != null)
        {
            _animationPlayer.MixerApplied -= AdvancePlayback;
            _animationPlayer.AnimationFinished -= FinishPlayback;
        }

        _animationPlayer = player;

        if (player == null)
        {
            return;
        }

        if (!player.HasAnimationLibrary(ClipLibraryName))
        {
            player.AddAnimationLibrary(ClipLibraryName, _clips);
        }

        player.MixerApplied += AdvancePlayback;
        player.AnimationFinished += FinishPlayback;

        if (_action != null && _clip != null)
        {
            Play(_action, _clip, _mode, 0f, _speed);
        }
    }

    private RigidPart? LoadRigidPart(int slot, string modelPath, bool isDriving)
    {
        if (_modelFactory.InstantiateCharacter(modelPath) is not { } root)
        {
            Log.Warning($"the part {modelPath} for slot {slot} of {_entry.Name} (type {_entry.Id}) did not load");

            return null;
        }

        var node = root.GetChildren().OfType<Node3D>().FirstOrDefault(child => Naming.IsGeometry(child.Name)) ?? root;
        var player = root.GetNodeOrNull<AnimationPlayer>(TopAnimationExtension.AnimationPlayerName);

        if (!isDriving && player != null)
        {
            PlayOverAndOver(player);
        }

        return new RigidPart(modelPath, root, node, player);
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

    private string? AddAnimation(RigClip clip)
    {
        if (_animationPlayer == null)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no part that plays actions and plays no {clip.Name}");

            return null;
        }

        var animation = clip.Animation ?? clip.Name;

        if (clip.FilePath == null || clip.FilePath == _contentPath)
        {
            if (_animationPlayer.HasAnimation(animation))
            {
                return animation;
            }

            Log.Warning($"{_entry.Name} (type {_entry.Id}) has no animation {animation} in {_contentPath}");

            return null;
        }

        var animationName = $"{ClipLibraryName}/{clip.Name}";

        if (_clips.HasAnimation(clip.Name))
        {
            return animationName;
        }

        if (_modelFactory.LoadAnimation(clip.FilePath, animation) is not { } loaded)
        {
            Log.Warning($"{_entry.Name} (type {_entry.Id}) found no animation {animation} in {clip.FilePath}");

            return null;
        }

        _clips.AddAnimation(clip.Name, loaded);

        return animationName;
    }

    private void AdvancePlayback()
    {
        if (_action is not { } action || _animationName is not { } animationName
            || _animationPlayer?.CurrentAnimation != animationName)
        {
            return;
        }

        var from = _position;

        _position = _animationPlayer.CurrentAnimationPosition;
        FireEventsBetween(action, from, _position);
    }

    private void FinishPlayback(StringName animationName)
    {
        if (_action is not { } action || _animationName != animationName.ToString())
        {
            return;
        }

        var from = _position;

        _position = 0;
        FireEventsBetween(action, from, double.PositiveInfinity);
        Fire(action, Top.Contracts.Tables.Rigs.AnimationEvent.End);

        if (_action != action || _mode != PlayMode.Loop || _animationPlayer == null || _animationPlayer.IsPlaying())
        {
            return;
        }

        _animationPlayer.Play(animationName, customSpeed: _speed);
        Fire(action, Top.Contracts.Tables.Rigs.AnimationEvent.Begin);
    }

    private void FireEventsBetween(RigAction action, double from, double to)
    {
        foreach (var animationEvent in action.Events ?? [])
        {
            if (animationEvent.Time >= from && animationEvent.Time < to)
            {
                Fire(action, animationEvent.Name);
            }
        }
    }

    private void Fire(RigAction action, string name)
    {
        AnimationEvent?.Invoke(action.Id, name);
    }

    private readonly record struct WieldStance(Stance Stance, int LeftHandItemType, int RightHandItemType)
    {
        public bool Matches(int leftHandItemType, int rightHandItemType)
        {
            return LeftHandItemType == leftHandItemType && RightHandItemType == rightHandItemType;
        }
    }

    private record Rig(Skeleton3D Skeleton, Skin Skin);

    private record Part(string ModelPath, IReadOnlyList<MeshInstance3D> Meshes);

    private record HeldItem(string ModelPath, int ItemType, Node3D Model);

    private record Attachment(uint CharacterDummy, uint ItemDummy);

    private record PartLayout(int DrivingSlot, Func<int, int?> ParentSlotOf);

    private record RigidPart(string ModelPath, Node3D Root, Node3D Node, AnimationPlayer? Player);
}
