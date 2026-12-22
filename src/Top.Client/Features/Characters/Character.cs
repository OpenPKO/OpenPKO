using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Combat;
using Top.Client.Features.Maps;
using Top.Client.Features.Skills;
using Top.Client.Features.SkillStates;
using Top.Client.Features.Stall;
using Top.Client.Features.World;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Effects;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;
using Top.Contracts;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Effects;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using Top.Contracts.Tables.Skills;
using Top.Logging;
using RigAnimationEvent = Top.Contracts.Tables.Rigs.AnimationEvent;

namespace Top.Client.Features.Characters;

public partial class Character : Node3D, IFollowedObject
{
    private const string BodyName = "Body";

    private const int WaitingAction = 1;

    private const int FightWaitingAction = 4;

    private const int RunAction = 5;

    private const int SeatAction = 16;

    private const int FightRunAction = 6;

    private const int ShowAction = 2;

    private const int FlyWaitingAction = 42;

    private const int FlyRunAction = 43;

    private const int FlyShowAction = 44;

    private const int FlySeatAction = 45;

    private const int FlyingWingEnergyPrefix = 95;

    private const int EnergyPerPrefix = 10;

    private const int NoItem = 0;

    private const int DieAction = 17;

    private const int FallDownAction = 39;

    private const int TreeShakeAction = 7;

    private const int OreMiddleAction = 10;

    private const int OreLowAction = 11;

    private const float OreHighShare = 0.67f;

    private const float OreLowShare = 0.33f;

    private const int NoEffect = 0;

    public const int NoDummy = -1;

    private const float RangedTargetDistance = 5;

    private const float IncomingProjectileHeight = 0.5f;

    private const int LowHpDummy = 4;

    private const int NoDurability = 0;

    private const float DeathTransitionDelay = 2f;

    private const float LegacyFramesPerSecond = 30f;

    private const float FadePerFrame = 0.03f;

    private const float FadeSeconds = 1f / FadePerFrame / LegacyFramesPerSecond;

    private const float FastRiseMetersPerFrame = 0.25f;

    private const int BossHpThreshold = 40_000;

    private static readonly NodePath TransparencyPath = "transparency";

    private static readonly NodePath HeightPath = "position:y";

    private static readonly int[] EffectSlots =
    [
        (int)EquipmentSlot.Wings, (int)EquipmentSlot.Cloak, (int)EquipmentSlot.Fairy, (int)EquipmentSlot.RearFairy,
        (int)EquipmentSlot.GlowApparel,
    ];

    private static readonly int[] RefineSlots = [(int)EquipmentSlot.RightHand, (int)EquipmentSlot.LeftHand];

    private CharacterBody _body = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private MapGrid _mapGrid = null!;

    private NameplateLayer _nameplates = null!;

    private EffectRenderer _effectRenderer = null!;

    private CharacterState _player = null!;

    private ItemTable _itemTable = null!;

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private RefineEffectTable _refineEffectTable = null!;

    private GemTable _gemTable = null!;

    private TextureCache _textureCache = null!;

    private PositionalSound _positionalSound = null!;

    private Dictionary<int, HandItem> _handItems = [];

    private readonly List<int> _itemPlayIds = [];

    private IReadOnlyList<ItemEffectPlay> _itemPlays = [];

    private int _itemChangeCount;

    private int _lowHpEffectId = NoEffect;

    private int? _lowHpPlayId;

    private AttachedEffectPlayer _attachedEffectPlayer = null!;

    private bool _isInFight = true;

    private bool _hasFlyingWings;

    private bool _isMountShown = true;

    private Mount? _mount;

    private float _rideHeight;

    private bool _isDeathEffectPlayed;

    private bool _isFadedOut;

    private bool _isHighlighted;

    private bool _castsShadow = true;

    private CharacterState _state = null!;

    private PlayRequest? _playing;

    private int? _pose;

    [Signal]
    public delegate void AnimationEventEventHandler(int action, string name);

    [Signal]
    public delegate void BodyShownEventHandler();

    [Signal]
    public delegate void LookShownEventHandler();

    public event Action<Character>? StateChanged;

    public CharacterState State
    {
        get => _state;
        private set
        {
            _state = value;
            StateChanged?.Invoke(this);
        }
    }

    public CharacterEntry Entry { get; private set; } = null!;

    public CharacterMotion Motion { get; private set; } = null!;

    public CharacterAttack Attack { get; private set; } = null!;

    public SkillStateList SkillStates { get; private set; } = null!;

    public Nameplate Nameplate { get; private set; } = null!;

    public HeadMark HeadMark { get; private set; } = null!;

    public StallStand StallStand { get; private set; } = null!;

    public Node3D CameraTarget { get; } = new Node3D { Name = nameof(CameraTarget) };

    public float HeightOffset { get; set; }

    public float RideHeight
    {
        get => _rideHeight;
        set
        {
            if (value == _rideHeight)
            {
                return;
            }

            _rideHeight = value;
            Motion.Place();
        }
    }

    public bool IsFlying => !IsShip && _mount == null && _hasFlyingWings;

    public bool IsBodyShown => _body.IsShown && !_isFadedOut;

    public bool IsShip => Entry.Body?.Kind == CharacterKind.Ship;

    public bool IsDead => State.IsDead;

    public SkillTargetType? LifeTarget => CastCheck.FindLifeTarget(State.ControlType);

    private bool IsInFightPose => _isInFight && _mount == null;

    // TODO: read a boss flag or a boss table when the server has one; until then the table HP marks a boss.
    public bool IsBoss => Entry.ControlType == ControlType.Monster && Entry.Level > 0 &&
                          Entry.Stats.Hp >= BossHpThreshold;

    public static Character Create(CharacterState state, CharacterEntry entry, ModelFactory modelFactory,
        TextureCache textureCache, RigTable rigTable, ItemTable itemTable, RefineEffectTable refineEffectTable,
        GemTable gemTable, ShipTable shipTable, ShipPartTable shipPartTable, MapGrid mapGrid,
        NameplateLayer nameplates, EffectRenderer effectRenderer, HitQueue hitQueue, CharacterState player,
        SkillStateTable skillStateTable, CharacterTable characterTable, PositionalSound positionalSound)
    {
        var character = new Character
        {
            Name = state.WorldId.ToString(),
            State = state,
            Entry = entry,
            _itemTable = itemTable,
            _characterTable = characterTable,
            _modelFactory = modelFactory,
            _rigTable = rigTable,
            _refineEffectTable = refineEffectTable,
            _gemTable = gemTable,
            _textureCache = textureCache,
            _shipTable = shipTable,
            _shipPartTable = shipPartTable,
            _mapGrid = mapGrid,
            _nameplates = nameplates,
            _effectRenderer = effectRenderer,
            _player = player,
            _positionalSound = positionalSound,
            SkillStates = new SkillStateList(skillStateTable),
        };

        character._handItems = RefineSlots.ToDictionary(slot => slot, slot => new HandItem(character, slot));
        character._body = character.LoadBody(modelFactory, rigTable, itemTable);
        character._body.Root.Name = BodyName;
        character._body.AnimationEvent += (action, name) =>
            character.EmitSignal(SignalName.AnimationEvent, action, name);
        character._body.AnimationEvent += (action, name) =>
        {
            if (!character.IsDead || action != DieAction)
            {
                return;
            }

            if (name == RigAnimationEvent.Death)
            {
                character.PlayDeathEffect();
            }
            else if (name == RigAnimationEvent.End)
            {
                character.FallDown();
            }
        };
        character._body.AnimationEvent += (_, name) => character.PlayAnimationEventEffects(name);
        character._body.AnimationEvent += (_, name) =>
            positionalSound.Play(entry.Sounds.SelectAnimationEventSound(name), character.Motion.MapPosition);
        character._body.AnimationEvent += (action, name) =>
        {
            if (action == TreeShakeAction && name == RigAnimationEvent.End
                                          && character.State.ControlType == CharacterControlType.MonsterTree)
            {
                character.PlayAction(WaitingAction, PlayMode.Loop, character.Motion.Crossfade);
            }
        };
        character.AddChild(character._body.Root);
        character._attachedEffectPlayer = new AttachedEffectPlayer(effectRenderer, character,
            entry.Effects.AttachedEffectIds);
        character._hasFlyingWings = state.Look is { } look && ReadFlyingWings(look) == true;

        character.Nameplate = nameplates.Add(character, entry.Size.Height, state, player);
        character.Nameplate.SetSkillStates(character.SkillStates, textureCache);

        character.Motion = CharacterMotion.Create(character, mapGrid);
        character.AddChild(character.Motion);

        character.Attack = CharacterAttack.Create(character, hitQueue);
        character.AddChild(character.Attack);
        character.AddChild(character.CameraTarget);
        character.AddChild(SkillStateLook.Create(character));
        character.AddChild(SkillStateMotion.Create(character, modelFactory));

        character.HeadMark = HeadMark.Create(character, modelFactory);
        character.AddChild(character.HeadMark);

        character.StallStand = StallStand.Create(character, modelFactory);
        character.AddChild(character.StallStand);

        character._body.Shown += character.ShowNameplate;
        character._body.Shown += () => character.EmitSignal(SignalName.BodyShown);
        character._body.Shown += character.RefreshLowHpEffect;
        character._body.LookShown += () => character.EmitSignal(SignalName.LookShown);

        return character;
    }

    public override void _Ready()
    {
        CheckFightZone();
        RefreshRide(IsFlying);

        if (IsDead)
        {
            Play(FallDownAction, PlayMode.Once);
        }
        else if (State.IsResting)
        {
            PlayAction(SeatAction, PlayMode.LastFrame);
        }
        else if (State.Posture is { } posture)
        {
            ShowPosture(posture, blend: 0f);
        }
        else if (State.ControlType == CharacterControlType.MonsterMine)
        {
            PlayDamagePose(blend: 0f);
        }
        else
        {
            PlayAction(WaitingAction, PlayMode.Loop);
        }

        PlaySpawnEffect();
        PlaySpawnTransitions();
        StartEffects();
    }

    public override void _EnterTree()
    {
        if (IsNodeReady())
        {
            StartEffects();
            RefreshLowHpEffect();
        }
    }

    public override void _ExitTree()
    {
        foreach (var id in _itemPlayIds)
        {
            _effectRenderer.Manager.Stop(id);
        }

        _attachedEffectPlayer.Stop();

        if (_lowHpPlayId is { } lowHp)
        {
            _effectRenderer.Manager.Stop(lowHp);
        }

        _effectRenderer.Manager.Unlink(this);

        foreach (var held in _handItems.Values)
        {
            _effectRenderer.Manager.Stop(held);
        }

        ClearEffects();
    }

    public void PlayAction(int action, PlayMode mode, float blend = 0f, float speed = 1f)
    {
        if (!IsDead)
        {
            Play(action, mode, blend, speed);
        }
    }

    public void Rest(float yaw)
    {
        Motion.TurnTo(yaw);

        if (State.IsResting)
        {
            return;
        }

        State = State with { IsResting = true };

        PlayAction(SeatAction, PlayMode.Once, Motion.Crossfade);
    }

    public void TakePosture(CharacterPosture posture)
    {
        var anchor = new Vector2(posture.Position.X, posture.Position.Y);

        State = State with { IsResting = false, Posture = null };

        if (Motion.MapPosition == anchor)
        {
            ShowPosture(posture, Motion.Crossfade);

            return;
        }

        Motion.WalkOnto(anchor, posture.Angle, () => ShowPosture(posture, Motion.Crossfade));
    }

    public void StandUp()
    {
        if (Motion.IsWalkingOnto)
        {
            Motion.Stop();

            return;
        }

        if (!State.IsResting && State.Posture == null)
        {
            return;
        }

        var hadPosture = State.Posture != null;

        State = State with { IsResting = false, Posture = null };

        if (hadPosture)
        {
            Motion.SnapTo(Motion.MapPosition);
        }

        PlayAction(WaitingAction, PlayMode.Loop, Motion.Crossfade);
    }

    public void Die()
    {
        if (IsDead)
        {
            return;
        }

        State = State with { LifeState = CharacterLifeState.Dying };

        Motion.Stop();
        SkillStates.Clear();
        _positionalSound.Play(Entry.Sounds.DeathPath, Motion.MapPosition);

        if (!_body.CanPlay(DieAction))
        {
            PlayDeathEffect();
            FallDown();

            return;
        }

        Play(DieAction, PlayMode.Once);

        if (_body.CountEvents(SelectPose(DieAction), RigAnimationEvent.Death) == 0)
        {
            PlayDeathEffect();
        }
    }

    public void PlayHitPose()
    {
        if (State.ControlType == CharacterControlType.MonsterTree)
        {
            PlayAction(TreeShakeAction, PlayMode.Once, Motion.Crossfade);
        }
    }

    public void Swing(int action, PlayMode mode, TimeSpan time, float minimumSpeed)
    {
        if (IsDead)
        {
            return;
        }

        _body.SwitchStance(true);
        Play(action, mode, Motion.Crossfade, duration: (float)time.TotalSeconds, minimumSpeed: minimumSpeed);
    }

    public void EndSwing()
    {
        if (!Motion.IsMoving)
        {
            PlayAction(WaitingAction, PlayMode.Loop, Motion.Crossfade);
        }
    }

    public void Revive()
    {
        if (!IsDead)
        {
            return;
        }

        State = State with { LifeState = CharacterLifeState.Idle };

        PlayAction(WaitingAction, PlayMode.Loop, Motion.Crossfade);
    }

    public void CheckFightZone()
    {
        var position = Motion.MapPosition;
        var isInFight = !_mapGrid.IsSafeAreaAt((int)Math.Floor(position.X), (int)Math.Floor(position.Y));

        if (isInFight == _isInFight)
        {
            return;
        }

        var playedPose = _playing is { } played ? SelectPose(played.Action) : (int?)null;

        _isInFight = isInFight;
        _body.SwitchStance(IsInFightPose);

        if (_playing is { } playing && SelectPose(playing.Action) != playedPose)
        {
            Play(playing.Action, playing.Mode, playing.Blend, playing.Speed, playing.Duration, playing.MinimumSpeed);
        }
    }

    public IEnumerable<uint> DummyIds => _body.DummyIds;

    public bool BindsFollowingEffects => IsShip;

    public Transform3D GetBodyTransform()
    {
        return _body.Root.CachedGlobalTransform;
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        return _body.GetDummyTransform(dummyId);
    }

    public Vector3? FindDummyPosition(uint dummyId)
    {
        return _body.FindDummyPosition(dummyId);
    }

    public Transform3D? GetItemDummyTransform(int slot, uint itemDummyId)
    {
        return _body.GetItemDummyTransform(slot, itemDummyId);
    }

    public IFollowedItem GetHandItem(EquipmentSlot slot)
    {
        return _handItems[(int)slot];
    }

    public int CountHitEvents(int action)
    {
        var pose = SelectPose(action);

        return _body.CountEvents(pose, RigAnimationEvent.Hit) + _body.CountEvents(pose, RigAnimationEvent.Mine) +
               _body.CountEvents(pose, RigAnimationEvent.Gather);
    }

    public void PlaySkillSounds(SkillEntry skill, CastEvent castEvent)
    {
        foreach (var sound in skill.Cast.Sounds)
        {
            if (sound.At == castEvent)
            {
                _positionalSound.Play(sound.Path, Motion.MapPosition);
            }
        }
    }

    public async Task PlayCastEffects(SkillEntry skill, CastEvent castEvent, Character? target)
    {
        foreach (var effect in skill.Cast.Effects)
        {
            if (effect.At == castEvent)
            {
                _ = PlayCastEffect(effect);
            }
        }

        if (target != null && skill.Cast.Projectile is { } projectile && projectile.At == castEvent
                                                    && await StartProjectile(projectile, skill, target,
                                                        FindProjectileStart(projectile),
                                                        FindProjectileEnd(skill.Target.Area?.Shape,
                                                            skill.Impact.TargetDummy, target)) is { } projectileId)
        {
            await _effectRenderer.WaitForImpact(projectileId);
        }
    }

    public async Task PlayIncomingProjectile(SkillEntry skill, Vector2 sourcePoint)
    {
        if (skill.Cast.Projectile is { } projectile)
        {
            var end = FindProjectileEnd(shape: null, skill.Impact.TargetDummy, this);
            var start = _effectRenderer.ToGlobal(_mapGrid.GroundPointAt(sourcePoint)) with
            {
                Y = end.Y + IncomingProjectileHeight,
            };

            if (await StartProjectile(projectile, skill, this, start, end) is { } projectileId)
            {
                await _effectRenderer.WaitForImpact(projectileId);
            }
        }

        PlayImpact(skill.Impact, this, Motion.MapPosition);
    }

    public void PlayImpact(SkillImpact impact, Character? target, Vector2 attackPoint)
    {
        _positionalSound.Play(impact.SoundPath, attackPoint);

        if (target != null && (!IsInstanceValid(target) || !target.IsInsideTree()))
        {
            return;
        }

        if (target != null && impact.EffectId is { } effectId)
        {
            _ = target.PlayEffect(effectId, impact.TargetDummy ?? NoDummy, loops: null, GetBodyTransform().Basis);
        }

        var ground = new Transform3D(Basis.Identity, _mapGrid.GroundPointAt(attackPoint));

        if (impact.GroundEffectId is { } groundEffectId)
        {
            _ = _effectRenderer.Start(groundEffectId, ground);
        }

        if (impact.WaterEffectId is { } waterEffectId
            && !_mapGrid.IsLandAt((int)Math.Floor(attackPoint.X), (int)Math.Floor(attackPoint.Y)))
        {
            _ = _effectRenderer.Start(waterEffectId, ground);
        }
    }

    public void ShowDamageNumber(DamageNumber number)
    {
        _effectRenderer.ShowDamageNumber(number.TexturePath, number.Amount,
            GetBodyTransform().Origin + (Vector3.Up * number.Rise), number.Delay);
    }

    public void SetHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;

        _body.SetHighlighted(isHighlighted);
        _mount?.SetHighlighted(isHighlighted);
    }

    public void SetTransparency(float transparency)
    {
        _body.SetTransparency(transparency);
    }

    public void TiltBody(Quaternion tilt)
    {
        _body.Root.Quaternion = tilt;
    }

    public void StopEffect(int playId)
    {
        _effectRenderer.Manager.Stop(playId);
    }

    public void ChangeLook(CharacterLook look)
    {
        var wasFlying = IsFlying;

        State = State with { Look = look };

        if (ReadFlyingWings(look) is { } hasFlyingWings)
        {
            _hasFlyingWings = hasFlyingWings;
        }

        _body.ChangeLook(look);
        ShowItemEffects();
        RefreshRide(wasFlying);
    }

    public void ChangeStallShown(bool isStallShown)
    {
        StallStand.ChangeShown(isStallShown);
        Nameplate.ChangeStallSignShown(isStallShown);
    }

    public void ChangeShadowCast(bool castsShadow)
    {
        _castsShadow = castsShadow;

        _body.ChangeShadowCast(castsShadow && !_isFadedOut);
        _mount?.ChangeShadowCast(castsShadow);
    }

    public void ChangeMountShown(bool isMountShown)
    {
        _isMountShown = isMountShown;

        RefreshRide(IsFlying);
    }

    public void ChangeFairyCondition(int itemId, int stamina, int growth)
    {
        if (State.Look is not { Fairy: { } fairy } look || fairy.ItemId != itemId)
        {
            return;
        }

        var changedFairy = fairy with { Stamina = stamina, Growth = growth };

        State = State with
        {
            Look = new CharacterLook(look.HairId, look.EquipmentIds, changedFairy, look.Durabilities,
                look.ForgeParameters, look.Energies),
        };
    }

    public void ChangeAttributes(ChangedAttributes changed)
    {
        State = State with
        {
            Level = changed.Level ?? State.Level,
            Hp = changed.Hp ?? State.Hp,
            MaxHp = changed.MaxHp ?? State.MaxHp,
            Sp = changed.Sp ?? State.Sp,
            MaxSp = changed.MaxSp ?? State.MaxSp,
            Job = changed.Job ?? State.Job,
            Experience = changed.Experience ?? State.Experience,
            LevelThreshold = changed.LevelThreshold ?? State.LevelThreshold,
            NextLevelThreshold = changed.NextLevelThreshold ?? State.NextLevelThreshold,
            Gold = changed.Gold ?? State.Gold,
            MoveSpeed = changed.MoveSpeed ?? State.MoveSpeed,
            AttackTime = changed.AttackTime ?? State.AttackTime,
            SkillPoints = changed.SkillPoints ?? State.SkillPoints,
            LifeSkillPoints = changed.LifeSkillPoints ?? State.LifeSkillPoints,
            StatPoints = changed.StatPoints ?? State.StatPoints,
            Fame = changed.Fame ?? State.Fame,
            RebirthLevel = changed.RebirthLevel ?? State.RebirthLevel,
            RebirthExperience = changed.RebirthExperience ?? State.RebirthExperience,
            Stats = MergeStats(State.Stats, changed.Stats),
            BaseStats = MergeStats(State.BaseStats, changed.BaseStats),
        };

        Nameplate.ChangeCharacter(State);

        if (changed.Hp != null || changed.MaxHp != null)
        {
            RefreshLowHpEffect();
        }

        if (changed.Hp != null && State.ControlType == CharacterControlType.MonsterMine)
        {
            PlayDamagePose(Motion.Crossfade);
        }
    }

    public void ChangePlayer(CharacterState player)
    {
        _player = player;
    }

    public void ChangeQuestMark(NpcQuestMark mark)
    {
        State = State with { QuestMark = mark };
    }

    public void ChangeTeamLeader(uint teamLeaderId)
    {
        State = State with { TeamLeaderId = teamLeaderId };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangePlayerKilling(PlayerKillingFlags flags)
    {
        State = State with { PlayerKilling = flags };

        Nameplate.ChangeCharacter(State);
        RefreshRide(IsFlying);
    }

    public void ChangeSide(int side)
    {
        State = State with { Side = side };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangeStallName(string stallName)
    {
        State = State with { StallName = stallName };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangeGuild(int guildId, string guildName, string guildMotto, int guildPermission)
    {
        State = State with
        {
            GuildId = guildId, GuildName = guildName, GuildMotto = guildMotto, GuildPermission = guildPermission
        };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangeShipLook(ShipLook look)
    {
        if (!IsShip)
        {
            Log.Info($"{State.Name} (type {Entry.Id}) is not a ship and shows no ship {look.ShipId}");

            return;
        }

        State = State with { ShipLook = look };

        _body.ShowParts(ShipParts.Select(look, _shipTable, _shipPartTable));
    }

    private static IReadOnlyDictionary<CharacterStat, int> MergeStats(IReadOnlyDictionary<CharacterStat, int> stats,
        IReadOnlyDictionary<CharacterStat, int>? changed)
    {
        if (changed == null)
        {
            return stats;
        }

        var merged = new Dictionary<CharacterStat, int>(stats);

        foreach (var (stat, value) in changed)
        {
            merged[stat] = value;
        }

        return merged;
    }

    private void ShowPosture(CharacterPosture posture, float blend)
    {
        State = State with { IsResting = false, Posture = posture };

        Motion.SnapTo(new Vector2(posture.Position.X, posture.Position.Y), posture.Angle);
        PlayAction(posture.Action, PlayMode.Loop, blend);
    }

    private void PlayDamagePose(float blend)
    {
        var share = (float)State.Hp / State.MaxHp;

        if (share > OreHighShare)
        {
            PlayAction(WaitingAction, PlayMode.Loop, blend);
        }
        else
        {
            PlayAction(share >= OreLowShare ? OreMiddleAction : OreLowAction, PlayMode.Once, blend);
        }
    }

    private void Play(int action, PlayMode mode, float blend = 0f, float speed = 1f, float duration = 0f,
        float minimumSpeed = 0f)
    {
        if (action == RunAction)
        {
            _body.SwitchStance(_isInFight);
        }

        _playing = new PlayRequest(action, mode, blend, speed, duration, minimumSpeed);

        if (_mount != null)
        {
            PlayMount(SelectGroundPose(action), blend, speed);
        }

        var pose = SelectPose(action);

        if (pose != _pose && pose == FightWaitingAction)
        {
            _positionalSound.Play(Entry.Sounds.BreathPath, Motion.MapPosition);
        }

        _pose = pose;
        _body.PlayAction(pose, mode, blend, speed, duration, minimumSpeed);
        _attachedEffectPlayer.ChangeRunning(action == RunAction);
        _mount?.ChangeRunning(action == RunAction);
    }

    private void Replay(PlayRequest playing)
    {
        Play(playing.Action, playing.Mode, playing.Blend, playing.Speed, playing.Duration, playing.MinimumSpeed);
    }

    private void PlayMount(int groundPose, float blend, float speed)
    {
        if (MountSeat.SelectMountAction(groundPose) is not { } mountAction)
        {
            _mount!.Visible = false;
            RideHeight = 0f;

            return;
        }

        _body.SwitchStance(false);
        _mount!.Visible = true;
        _mount.PlayAction(mountAction, blend, speed);
        _mount.SeatRider();
    }

    private void RefreshRide(bool wasFlying)
    {
        var seat = FindMountSeat();
        var isMountChanged = seat != _mount?.Seat;

        if (isMountChanged)
        {
            RemoveMount();

            if (seat != null)
            {
                AddMount(seat);
            }
        }

        HeadMark.ChangeFlight(IsFlying);
        Nameplate.IsFlying = IsFlying;

        if ((!isMountChanged && IsFlying == wasFlying) || IsDead || _playing is not { } playing)
        {
            return;
        }

        if (isMountChanged && _mount == null && playing.Action != RunAction)
        {
            PlayAction(WaitingAction, PlayMode.Loop, Motion.Crossfade);
        }
        else
        {
            Replay(playing);
        }
    }

    private MountSeat? FindMountSeat()
    {
        if (!_isMountShown || IsShip || State.ControlType != CharacterControlType.Player
            || State.PlayerKilling != PlayerKillingFlags.None || State.Look is not { } look)
        {
            return null;
        }

        var itemId = GetLinkValue(look.EquipmentIds, (int)EquipmentSlot.Mount);

        return itemId != 0 && _itemTable.TryGetById(itemId, out var item) && item.Mount is { } mount
            ? MountSeat.Find(mount, Entry.Id)
            : null;
    }

    private void AddMount(MountSeat seat)
    {
        if (!_characterTable.TryGetById(seat.CharacterId, out var entry))
        {
            Log.Warning($"{State.Name} rides mount character {seat.CharacterId}, which is not in the character table");

            return;
        }

        _mount = Mount.Create(this, seat, entry, _modelFactory, _rigTable, _itemTable, _effectRenderer,
            _positionalSound);
        _mount.ChangeShadowCast(_castsShadow);
        _mount.SetHighlighted(_isHighlighted);
        _mount.Visible = false;
        AddChild(_mount);
    }

    private void RemoveMount()
    {
        if (_mount == null)
        {
            return;
        }

        RemoveChild(_mount);
        _mount.QueueFree();
        _mount = null;
        RideHeight = 0f;

        if (State.PlayerKilling != PlayerKillingFlags.None)
        {
            _isInFight = true;
        }

        _body.SwitchStance(IsInFightPose);
    }

    private void PlayDeathEffect()
    {
        if (_isDeathEffectPlayed)
        {
            return;
        }

        _isDeathEffectPlayed = true;
        _ = PlayEffect(Entry.Effects.DeathEffectId, NoDummy, loops: null);
    }

    private void FallDown()
    {
        Play(FallDownAction, PlayMode.Once);

        var tween = CreateTween();

        tween.TweenInterval(DeathTransitionDelay);
        tween.TweenCallback(Callable.From(PlayDeathTransitions));
    }

    // TODO: Play the other death and spawn transitions (sink, helix, disappear, cyclone). A fast sink moves nothing in
    // the reference build, because the height offset starts at 0.
    private void PlayDeathTransitions()
    {
        foreach (var transition in Entry.Transitions.Death)
        {
            switch (transition)
            {
                case Transition.FadeOut:
                    FadeOut();

                    break;
                case Transition.FastRise:
                    CreateTween().SetLoops()
                        .TweenProperty(_body.Root, HeightPath, FastRiseMetersPerFrame, 1f / LegacyFramesPerSecond)
                        .AsRelative();

                    break;
            }
        }
    }

    private void FadeOut()
    {
        var meshes = _body.ListMeshes().ToList();

        if (meshes.Count == 0)
        {
            return;
        }

        var tween = CreateTween().SetParallel();

        foreach (var mesh in meshes)
        {
            tween.TweenProperty(mesh, TransparencyPath, 1f, FadeSeconds);
        }

        tween.Chain().TweenCallback(Callable.From(() =>
        {
            _isFadedOut = true;
            _body.ChangeShadowCast(false);
            Nameplate.IsBodyShown = false;
            _effectRenderer.Manager.Stop(this);
        }));
    }

    private void ShowNameplate()
    {
        Nameplate.IsBodyShown = true;

        if (IsInsideTree())
        {
            _nameplates.Move(Nameplate);
        }
    }

    private void ClearEffects()
    {
        _itemPlayIds.Clear();
        _itemPlays = [];
        _itemChangeCount++;
        _lowHpEffectId = NoEffect;
        _lowHpPlayId = null;
    }

    private void PlaySpawnEffect()
    {
        if (State.LifeState == CharacterLifeState.Spawning && Entry.Effects.SpawnEffectId != NoEffect)
        {
            _ = _effectRenderer.Start(Entry.Effects.SpawnEffectId,
                new Transform3D(Basis.Identity, _effectRenderer.ToLocal(GlobalPosition)));
        }
    }

    private void PlaySpawnTransitions()
    {
        if (State.LifeState != CharacterLifeState.Spawning || !Entry.Transitions.Spawn.Contains(Transition.FadeIn))
        {
            return;
        }

        _body.SetFadeOpacity(0f);

        if (_body.IsShown)
        {
            FadeIn();
        }
        else
        {
            _body.Shown += FadeIn;
        }
    }

    private void FadeIn()
    {
        _body.Shown -= FadeIn;

        CreateTween().TweenMethod(Callable.From<float>(_body.SetFadeOpacity), 0f, 1f, FadeSeconds);
    }

    private void StartEffects()
    {
        ShowItemEffects();
        _attachedEffectPlayer.Start();
    }

    private async void RefreshLowHpEffect()
    {
        if (!_body.IsShown)
        {
            return;
        }

        var hpRatio = State.MaxHp > 0 ? (float)State.Hp / State.MaxHp : 1f;
        var effectId = Entry.Effects.LowHp.Where(effect => hpRatio < effect.Below).MinBy(effect => effect.Below)
            ?.EffectId ?? NoEffect;

        if (effectId == _lowHpEffectId)
        {
            return;
        }

        if (_lowHpPlayId is { } playing)
        {
            _effectRenderer.Manager.Stop(playing);
        }

        _lowHpEffectId = effectId;
        _lowHpPlayId = null;

        var id = await PlayEffect(effectId, LowHpDummy, loops: true);

        if (_lowHpEffectId == effectId)
        {
            _lowHpPlayId = id;
        }
        else if (id is { } stale)
        {
            _effectRenderer.Manager.Stop(stale);
        }
    }

    private void PlayAnimationEventEffects(string name)
    {
        foreach (var effect in Entry.Effects.AnimationEventEffects)
        {
            if (effect.Event == name)
            {
                _ = PlayEffect(effect.EffectId, effect.Dummy, loops: null);
            }
        }
    }

    public async Task<int?> PlayEffect(int effectId, int dummy, bool? loops, Basis? direction = null)
    {
        if (effectId == NoEffect || await _effectRenderer.FindEntry(effectId) is not { } entry)
        {
            return null;
        }

        if (dummy >= 0 && GetDummyTransform((uint)dummy) != null)
        {
            return await Start(entry, FollowMode.Bind, (uint)dummy, loops ?? entry.Loops);
        }

        return entry.Dummies is [>= 0 and var recordDummy, ..]
            ? await Start(entry, entry.Follow, (uint)recordDummy, loops ?? entry.Loops, direction: direction)
            : await Start(entry, FollowMode.Follow, 0, loops ?? entry.Loops);
    }

    private async Task<int?> PlayCastEffect(CastEffect effect)
    {
        if (effect.ItemDummy is not { } itemDummy)
        {
            return await PlayEffect(effect.EffectId, effect.Dummy ?? NoDummy, loops: null);
        }

        return await _effectRenderer.FindEntry(effect.EffectId) is { } entry
            ? await Start(entry, FollowMode.Bind, (uint)itemDummy, entry.Loops, _handItems[FindAttackSlot()])
            : null;
    }

    private async Task<int?> StartProjectile(CastProjectile projectile, SkillEntry skill, Character target,
        Vector3 start, Vector3 end)
    {
        var area = skill.Target.Area;
        var isFan = area is { Shape: SkillAreaShape.Fan };
        float? speed = projectile.Speed > 0 ? projectile.Speed : null;
        float? distance = isFan ? area!.Radius : null;

        if (projectile.ProjectileGroupId is { } groupId)
        {
            return target.StopIfRemoved(StopIfRemoved(await _effectRenderer.StartProjectileGroup(groupId, start, end,
                target, speed, distance, isFan ? Mathf.DegToRad(area!.Angle) : ProjectilePlayback.DefaultFanAngle)));
        }

        return projectile.ProjectileId is { } projectileId
            ? target.StopIfRemoved(StopIfRemoved(await _effectRenderer.StartProjectile(projectileId, start, end,
                target, speed, distance)))
            : null;
    }

    private int FindAttackSlot()
    {
        return _body.IsHolding((int)EquipmentSlot.RightHand)
            ? (int)EquipmentSlot.RightHand
            : (int)EquipmentSlot.LeftHand;
    }

    private Vector3 FindProjectileStart(CastProjectile projectile)
    {
        if (projectile.Dummy is { } actionDummy && GetDummyTransform((uint)actionDummy) is { } dummy)
        {
            return dummy.Origin;
        }

        if (projectile.ItemDummy is { } itemDummy
            && GetItemDummyTransform(FindAttackSlot(), (uint)itemDummy) is { } item)
        {
            return item.Origin;
        }

        return GetBodyTransform().Origin;
    }

    private Vector3 FindProjectileEnd(SkillAreaShape? shape, int? targetDummy, Character target)
    {
        var end = targetDummy is { } dummyId && target.GetDummyTransform((uint)dummyId) is { } dummy
            ? dummy.Origin
            : target.GetBodyTransform().Origin;

        if (shape is not (SkillAreaShape.Fan or SkillAreaShape.Stick))
        {
            return end;
        }

        var body = GetBodyTransform().Origin;
        var toEnd = new Vector3(end.X - body.X, 0, end.Z - body.Z).Normalized() * RangedTargetDistance;

        return new Vector3(body.X + toEnd.X, end.Y, body.Z + toEnd.Z);
    }

    private async void ShowItemEffects()
    {
        ShowItemLights();

        var plays = State.Look is { } look ? ListItemEffects(look).Concat(ListRefineEffects(look)).ToList() : [];

        if (plays.SequenceEqual(_itemPlays))
        {
            return;
        }

        _itemPlays = plays;

        var changeCount = ++_itemChangeCount;

        foreach (var id in _itemPlayIds)
        {
            _effectRenderer.Manager.Stop(id);
        }

        _itemPlayIds.Clear();

        foreach (var play in plays)
        {
            if (await _effectRenderer.FindEntry(play.EffectId) is not { } entry
                || await Start(entry, play.Follow, play.Dummy, loops: true, play.Followed, play.Scale, play.Alpha)
                    is not { } started)
            {
                continue;
            }

            if (changeCount == _itemChangeCount)
            {
                _itemPlayIds.Add(started);
            }
            else
            {
                _effectRenderer.Manager.Stop(started);
            }
        }
    }

    private IEnumerable<ItemEffectPlay> ListItemEffects(CharacterLook look)
    {
        foreach (var slot in EffectSlots)
        {
            var itemId = GetLinkValue(look.EquipmentIds, slot);
            var apparelId = slot == (int)EquipmentSlot.Fairy && itemId != 0
                ? GetLinkValue(look.EquipmentIds, (int)EquipmentSlot.FairyApparel)
                : 0;

            itemId = apparelId != 0 ? apparelId : itemId;

            if (itemId == 0 || (look.Durabilities != null && GetLinkValue(look.Durabilities, slot) <= NoDurability)
                            || !_itemTable.TryGetById(itemId, out var item))
            {
                continue;
            }

            foreach (var effect in item.Effects)
            {
                if (effect.Trigger != ItemEffectTrigger.Equipped
                    || (effect.CharacterIds is { Length: > 0 } characterIds && !characterIds.Contains(Entry.Id)))
                {
                    continue;
                }

                yield return new ItemEffectPlay(this, effect.EffectId,
                    effect.Dummy != null ? FollowMode.Bind : FollowMode.Follow, (uint)(effect.Dummy ?? 0),
                    effect.Scale is { } scale ? new Vector3(scale.X, scale.Y, scale.Z) : null, null);
            }
        }
    }

    private async void ShowItemLights()
    {
        var look = State.Look;

        foreach (var slot in RefineSlots)
        {
            var texturePath = look != null ? FindLightTexturePath(look, slot) : null;
            var texture = texturePath != null ? await _textureCache.Read(texturePath) : null;

            if (State.Look == look)
            {
                _body.ShowItemLight(slot, texture);
            }
        }
    }

    private string? FindLightTexturePath(CharacterLook look, int slot)
    {
        return FindRefine(look, slot) is { Entry: var entry, Refine: var refine }
            ? entry.Lights.FirstOrDefault(light => light.RefineType == refine.RefineType
                                                   && light.Level == refine.EffectLevel)?.TexturePath
            : null;
    }

    private IEnumerable<ItemEffectPlay> ListRefineEffects(CharacterLook look)
    {
        foreach (var slot in RefineSlots)
        {
            if (FindRefine(look, slot) is not { Entry: var refineEffects, Refine: var refine })
            {
                continue;
            }

            foreach (var effect in refineEffects.Effects)
            {
                if (effect.RefineType == refine.RefineType && effect.CharacterId == Entry.Id
                                                           && effect.Level == refine.EffectLevel)
                {
                    yield return new ItemEffectPlay(_handItems[slot], effect.EffectId, FollowMode.Bind,
                        (uint)effect.Dummy, Vector3.One * effect.Scale, refine.Alpha);
                }
            }
        }
    }

    private HandRefine? FindRefine(CharacterLook look, int slot)
    {
        var forgeParameter = look.ForgeParameters != null ? GetLinkValue(look.ForgeParameters, slot) : 0;

        return forgeParameter != 0
               && _refineEffectTable.TryGetById(_body.GetHeldItemId(look, slot), out var entry)
               && ItemRefine.Read(forgeParameter, _gemTable) is { } refine
            ? new HandRefine(entry, refine)
            : null;
    }

    private static int GetLinkValue(IReadOnlyList<int> values, int index)
    {
        return index < values.Count ? values[index] : 0;
    }

    private static bool? ReadFlyingWings(CharacterLook look)
    {
        if (look.Energies is not { } energies)
        {
            return null;
        }

        const int slot = (int)EquipmentSlot.Wings;

        return GetLinkValue(look.EquipmentIds, slot) != NoItem
               && (look.Durabilities == null || GetLinkValue(look.Durabilities, slot) > NoDurability)
               && GetLinkValue(energies, slot) / EnergyPerPrefix == FlyingWingEnergyPrefix;
    }

    private static int SelectFlyPose(int pose)
    {
        return pose switch
        {
            WaitingAction or FightWaitingAction => FlyWaitingAction,
            RunAction or FightRunAction => FlyRunAction,
            ShowAction => FlyShowAction,
            SeatAction => FlySeatAction,
            _ => pose,
        };
    }

    private async Task<int?> Start(EffectEntry entry, FollowMode follow, uint dummyId, bool loops,
        IFollowedObject? followed = null, Vector3? scale = null, float? alpha = null, Basis? direction = null)
    {
        return StopIfRemoved(await _effectRenderer.Start(entry, followed ?? this, follow, dummyId, loops, scale,
            alpha, direction));
    }

    private int? StopIfRemoved(int? id)
    {
        if (id is not { } started || (IsInstanceValid(this) && IsInsideTree()))
        {
            return id;
        }

        _effectRenderer.Manager.Stop(started);

        return null;
    }

    private int SelectPose(int action)
    {
        var pose = SelectGroundPose(action);

        if (_mount != null)
        {
            return MountSeat.SelectMountAction(pose) != null ? _mount.Seat.RiderActionId : pose;
        }

        if (!IsFlying)
        {
            return pose;
        }

        var flyPose = SelectFlyPose(pose);

        return _body.CanPlay(flyPose) ? flyPose : pose;
    }

    private int SelectGroundPose(int action)
    {
        var pose = (IsInFightPose, action) switch
        {
            (true, WaitingAction) => FightWaitingAction,
            (true, RunAction) => FightRunAction,
            (false, FightWaitingAction) => WaitingAction,
            _ => action,
        };

        return _body.CanPlay(pose) ? pose : action;
    }

    private CharacterBody LoadBody(ModelFactory modelFactory, RigTable rigTable, ItemTable itemTable)
    {
        return IsShip && State.ShipLook is { } shipLook
            ? CharacterBody.LoadParts(Entry, ShipParts.Select(shipLook, _shipTable, _shipPartTable), modelFactory,
                rigTable)
            : CharacterBody.Load(Entry, State.Look, modelFactory, rigTable, itemTable);
    }

    private record PlayRequest(int Action, PlayMode Mode, float Blend, float Speed, float Duration,
        float MinimumSpeed);

    private record HandRefine(RefineEffectEntry Entry, ItemRefine Refine);

    private record ItemEffectPlay(
        IFollowedObject Followed,
        int EffectId,
        FollowMode Follow,
        uint Dummy,
        Vector3? Scale,
        float? Alpha);

    private class HandItem(Character character, int slot) : IFollowedItem
    {
        public Transform3D GetBodyTransform()
        {
            return character.GetBodyTransform();
        }

        public Transform3D? GetDummyTransform(uint dummyId)
        {
            return character.GetItemDummyTransform(slot, dummyId);
        }
    }
}
