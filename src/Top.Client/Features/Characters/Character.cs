using System;
using Godot;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Maps;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Characters.Bodies;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using Top.Logging;
using RigAnimationEvent = Top.Contracts.Tables.Rigs.AnimationEvent;

namespace Top.Client.Features.Characters;

public partial class Character : Node3D
{
    private const string BodyName = "Body";

    private const int WaitingAction = 1;

    private const int FightWaitingAction = 4;

    private const int RunAction = 5;

    private const int FightRunAction = 6;

    private const int DieAction = 17;

    private const int FallDownAction = 39;

    private CharacterBody _body = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private MapGrid _mapGrid = null!;

    private NameplateLayer _nameplates = null!;

    private bool _isInFight = true;

    private PlayRequest? _playing;

    [Signal]
    public delegate void AnimationEventEventHandler(int action, string name);

    [Signal]
    public delegate void BodyShownEventHandler();

    [Signal]
    public delegate void LookShownEventHandler();

    public CharacterState State { get; private set; } = null!;

    public CharacterEntry Entry { get; private set; } = null!;

    public CharacterMotion Motion { get; private set; } = null!;

    public Nameplate Nameplate { get; private set; } = null!;

    public float HeightOffset { get; set; }

    public bool IsBodyShown => _body.IsShown;

    public bool IsBoat => Entry.Body?.Kind == CharacterKind.Boat;

    public bool IsDead => State.IsDead;

    public static Character Create(CharacterState state, CharacterEntry entry, ModelFactory modelFactory,
        RigTable rigTable, ItemTable itemTable, ShipTable shipTable,
        ShipPartTable shipPartTable, MapGrid mapGrid, NameplateLayer nameplates, CharacterState player)
    {
        var character = new Character
        {
            Name = state.WorldId.ToString(),
            State = state,
            Entry = entry,
            _shipTable = shipTable,
            _shipPartTable = shipPartTable,
            _mapGrid = mapGrid,
            _nameplates = nameplates,
        };

        character._body = character.LoadBody(modelFactory, rigTable, itemTable);
        character._body.Root.Name = BodyName;
        character._body.AnimationEvent += (action, name) =>
            character.EmitSignal(SignalName.AnimationEvent, action, name);
        character._body.AnimationEvent += (action, name) =>
        {
            if (character.IsDead && action == DieAction && name == RigAnimationEvent.End)
            {
                character.Play(FallDownAction, PlayMode.Once);
            }
        };
        character.AddChild(character._body.Root);

        character.Nameplate = nameplates.Add(character, entry.Size.Height, state, player);

        character.Motion = CharacterMotion.Create(character, mapGrid);
        character.AddChild(character.Motion);

        character._body.Shown += character.ShowNameplate;
        character._body.Shown += () => character.EmitSignal(SignalName.BodyShown);
        character._body.LookShown += () => character.EmitSignal(SignalName.LookShown);

        return character;
    }

    public override void _Ready()
    {
        CheckFightZone();

        if (IsDead)
        {
            Play(FallDownAction, PlayMode.Once);
        }
        else
        {
            PlayAction(WaitingAction, PlayMode.Loop);
        }
    }

    public void PlayAction(int action, PlayMode mode, float blend = 0f, float speed = 1f)
    {
        if (!IsDead)
        {
            Play(action, mode, blend, speed);
        }
    }

    public void Die()
    {
        if (IsDead)
        {
            return;
        }

        State = State with { LifeState = CharacterLifeState.Dying };

        Motion.Stop();
        Play(_body.CanPlay(DieAction) ? DieAction : FallDownAction, PlayMode.Once);
    }

    // TODO: Switch the weapons to the hands when an attack starts, also in a safe zone (STAttack in the reference).
    // TODO: Keep the weapons on the back while the character rides a mount out of a player killing zone.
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
        _body.SwitchStance(isInFight);

        if (_playing is { } playing && SelectPose(playing.Action) != playedPose)
        {
            Play(playing.Action, playing.Mode, playing.Blend, playing.Speed);
        }
    }

    public Transform3D? GetDummyTransform(uint dummyId)
    {
        return _body.GetDummyTransform(dummyId);
    }

    public void ChangeLook(CharacterLook look)
    {
        State = State with { Look = look };

        _body.ChangeLook(look);
    }

    public void ChangeFairyCondition(int itemId, int stamina, int growth)
    {
        if (State.Look is not { Fairy: { } fairy } look || fairy.ItemId != itemId)
        {
            return;
        }

        var changedFairy = fairy with { Stamina = stamina, Growth = growth };

        State = State with { Look = new CharacterLook(look.HairId, look.EquipmentIds, changedFairy) };
    }

    public void ChangeAttributes(ChangedAttributes changed)
    {
        State = State with
        {
            Level = changed.Level ?? State.Level,
            Health = changed.Health ?? State.Health,
            MaxHealth = changed.MaxHealth ?? State.MaxHealth,
            Mana = changed.Mana ?? State.Mana,
            MaxMana = changed.MaxMana ?? State.MaxMana,
            Job = changed.Job ?? State.Job,
            Experience = changed.Experience ?? State.Experience,
            LevelThreshold = changed.LevelThreshold ?? State.LevelThreshold,
            NextLevelThreshold = changed.NextLevelThreshold ?? State.NextLevelThreshold,
            Gold = changed.Gold ?? State.Gold,
            MoveSpeed = changed.MoveSpeed ?? State.MoveSpeed,
        };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangeTeamLeader(uint teamLeaderId)
    {
        State = State with { TeamLeaderId = teamLeaderId };

        Nameplate.ChangeCharacter(State);
    }

    public void ChangeShipLook(ShipLook look)
    {
        if (!IsBoat)
        {
            Log.Info($"{State.Name} (type {Entry.Id}) is not a boat and shows no ship {look.ShipId}");

            return;
        }

        _body.ShowParts(SelectShipParts(look));
    }

    private void Play(int action, PlayMode mode, float blend = 0f, float speed = 1f)
    {
        _playing = new PlayRequest(action, mode, blend, speed);
        _body.PlayAction(SelectPose(action), mode, blend, speed);
    }

    private void ShowNameplate()
    {
        Nameplate.IsBodyShown = true;

        if (IsInsideTree())
        {
            _nameplates.Move(Nameplate);
        }
    }

    private int SelectPose(int action)
    {
        var pose = (_isInFight, action) switch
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
        return IsBoat && State.ShipLook is { } shipLook
            ? CharacterBody.LoadParts(Entry, SelectShipParts(shipLook), modelFactory, rigTable)
            : CharacterBody.Load(Entry, State.Look, modelFactory, rigTable, itemTable);
    }

    private string?[] SelectShipParts(ShipLook look)
    {
        var parts = new string?[BoatSlots.Count];

        if (_shipTable.TryGetById(look.ShipId, out var ship))
        {
            parts[(int)BoatSlot.Hull] = FindShipPartPath(ship.HullPartId);
        }
        else
        {
            Log.Warning($"{State.Name} (type {Entry.Id}) is ship {look.ShipId}, which the ship table does not carry");
        }

        parts[(int)BoatSlot.Bow] = FindShipPartPath(look.BowId);

        if (_shipPartTable.TryGetById(look.EngineId, out var engine))
        {
            parts[(int)BoatSlot.Engine] = engine.ModelPath;

            for (var propeller = 0; propeller < Math.Min(engine.PropellerPartIds.Length, BoatSlots.PropellerCount); propeller++)
            {
                parts[(int)BoatSlot.Propeller1 + propeller] = FindShipPartPath(engine.PropellerPartIds[propeller]);
            }
        }

        return parts;
    }

    private string? FindShipPartPath(int partId)
    {
        return _shipPartTable.TryGetById(partId, out var part) ? part.ModelPath : null;
    }

    private record PlayRequest(int Action, PlayMode Mode, float Blend, float Speed);
}
