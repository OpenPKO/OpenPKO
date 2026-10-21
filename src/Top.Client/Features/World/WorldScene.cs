using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Camera;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Hud;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Bag;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.Lobby.Select;
using Top.Client.Features.Maps;
using Top.Client.Features.NpcDialogs;
using Top.Client.Features.Party;
using Top.Client.Features.Quests;
using Top.Client.Features.Respawn;
using Top.Client.Features.SceneEvents;
using Top.Client.Messages;
using Top.Client.Messages.Chat.Events;
using Top.Client.Messages.Inventory.Commands;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Inventory.Events;
using Top.Client.Messages.NpcDialog.Events;
using Top.Client.Messages.Party.Commands;
using Top.Client.Messages.Party.Events;
using Top.Client.Messages.Play.Commands;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Play.Events;
using Top.Client.Messages.Quests.Commands;
using Top.Client.Messages.Quests.Events;
using Top.Client.Rendering.Effects;
using Top.Client.UI.Cursors;
using Top.Client.UI.Localization;
using Top.Contracts;
using Top.Contracts.Assets.Maps;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;
using Top.Contracts.Tables.Ships;
using Top.Contracts.Tables.World;
using Top.Logging;

namespace Top.Client.Features.World;

public partial class WorldScene : Node
{
    private const string SeaRegionKey = "world.sea-region";

    private static readonly StringName InventoryAction = "inventory";

    private static readonly StringName QuestLogAction = "quest_log";

    private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

    private readonly List<IDisposable> _subscriptions = [];

    private readonly InputGate _inputGate = new InputGate();

    private readonly PartyInviteQueue _partyInviteQueue = new();

    private readonly NpcDialog _npcDialog = new();

    private readonly NpcDialogRequest _npcDialogRequest = new();

    private readonly QuestLog _questLog = new();

    private readonly SceneEventRequest _sceneEventRequest = new();

    private readonly DeathPrompt _deathPrompt = new();

    private PartyRoster _party = null!;

    private CharacterInventory _inventory = null!;

    private CharacterTable _characterTable = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private RefineEffectTable _refineEffectTable = null!;

    private GemTable _gemTable = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private AreaTable _areaTable = null!;

    private SceneEventTable _sceneEventTable = null!;

    private Session _session = null!;

    private IServerConnection _connection = null!;

    private ServerContent _content = null!;

    private SceneRouter _router = null!;

    private WorldPayload _payload = null!;

    private WorldCursorService _worldCursorService = null!;

    private Localizer _localizer = null!;

    private FloatingOrigin _floatingOrigin = null!;

    private CharacterRegistry _characterRegistry = null!;

    private SceneEventRegistry _sceneEventRegistry = null!;

    private Character? _player;

    private PredictedMotion? _predictedMotion;

    private Walkability? _walkability;

    private LinkPlaceLookup _linkPlaces = null!;

    private string? _entryFailureText;

    private TipTable _tipTable = null!;

    private Destination? _destination;

    private ZoneWatcher? _zoneWatcher;

    private bool _isLeaving;

    [Signal]
    public delegate void PlayerDiedEventHandler();

    [Export] public Node3D WorldRoot { get; set; } = null!;

    [Export] public Map Map { get; set; } = null!;

    [Export] public FollowCamera Camera { get; set; } = null!;

    [Export] public Node3D Characters { get; set; } = null!;

    [Export] public PlayerController PlayerController { get; set; } = null!;

    [Export] public NameplateLayer Nameplates { get; set; } = null!;

    [Export] public Node3D SceneEvents { get; set; } = null!;

    [Export] public PackedScene SceneEventMarkerScene { get; set; } = null!;

    [Export] public HudScreen Hud { get; set; } = null!;

    [Export] public LoadingScreen LoadingScreen { get; set; } = null!;

    [Export] public GameMenu GameMenu { get; set; } = null!;

    public Character? Player => _player;

    public Walkability? Walkability => _walkability;

    public CharacterRegistry CharacterRegistry => _characterRegistry;

    public EffectRenderer EffectRenderer { get; private set; } = null!;

    public EffectLibrary EffectLibrary => _content.EffectLibrary;

    public void Setup(Session session, IServerConnection connection, ServerContent content,
        SceneRouter router, WorldPayload payload, WorldCursorService worldCursorService, Localizer localizer)
    {
        _session = session;
        _connection = connection;
        _content = content;
        _router = router;
        _payload = payload;
        _worldCursorService = worldCursorService;
        _localizer = localizer;
        _party = new PartyRoster(payload.EnteredMap.Character.WorldId);
        _inventory = new CharacterInventory(payload.EnteredMap);

        LoadingScreen.Setup(localizer);
        GameMenu.Setup(localizer);
    }

    public override void _Ready()
    {
        _subscriptions.Add(_connection.Subscribe<PlayEndedEvent>(ReturnToCharacterSelect));
        _subscriptions.Add(_connection.Subscribe<EndPlayFailedEvent>(ReportEndPlayFailure));
        _subscriptions.Add(_connection.Subscribe<MapEnteredEvent>(SwitchMap));
        _subscriptions.Add(_connection.Subscribe<BeginPlayFailedEvent>(ReportBeginPlayFailure));
        _subscriptions.Add(_connection.Subscribe<CharacterAppearedEvent>(AddSeenCharacter));
        _subscriptions.Add(_connection.Subscribe<CharacterDisappearedEvent>(RemoveCharacter));
        _subscriptions.Add(_connection.Subscribe<CharacterMovedEvent>(FollowCharacter));
        _subscriptions.Add(_connection.Subscribe<GroundItemAppearedEvent>(AddGroundItem));
        _subscriptions.Add(_connection.Subscribe<GroundItemDisappearedEvent>(RemoveGroundItem));
        _subscriptions.Add(_connection.Subscribe<ActionFailedEvent>(RecoverFromFailedAction));
        _subscriptions.Add(_connection.Subscribe<PreMoveTimeChangedEvent>(ChangePreMoveTime));
        _subscriptions.Add(_connection.Subscribe<CharacterAttributesChangedEvent>(ChangeAttributes));
        _subscriptions.Add(_connection.Subscribe<CharacterHitEvent>(ApplyHit));
        _subscriptions.Add(_connection.Subscribe<ReviveOfferedEvent>(ShowReviveOffer));
        _subscriptions.Add(_connection.Subscribe<CharacterLookChangedEvent>(ChangeLook));
        _subscriptions.Add(_connection.Subscribe<FairyConditionChangedEvent>(ChangeFairyCondition));
        _subscriptions.Add(_connection.Subscribe<ShipLookChangedEvent>(ChangeShipLook));
        _subscriptions.Add(_connection.Subscribe<PartyInvitedEvent>(HandleInvited));
        _subscriptions.Add(_connection.Subscribe<PartyInviteEndedEvent>(HandleInviteEnded));
        _subscriptions.Add(_connection.Subscribe<PartyChangedEvent>(ChangeParty));
        _subscriptions.Add(_connection.Subscribe<PartyMemberVitalsChangedEvent>(ChangePartyMemberVitals));
        _subscriptions.Add(_connection.Subscribe<CharacterTeamLeaderChangedEvent>(ChangeTeamLeader));
        _subscriptions.Add(_connection.Subscribe<BagChangedEvent>(ChangeBag));
        _subscriptions.Add(_connection.Subscribe<TemporaryBagChangedEvent>(ChangeTemporaryBag));
        _subscriptions.Add(_connection.Subscribe<BagLockReportedEvent>(ChangeBagLock));
        _subscriptions.Add(_connection.Subscribe<ItemActionFailedEvent>(ReportItemActionFailure));
        _subscriptions.Add(_connection.Subscribe<NpcDialogPageShownEvent>(ShowNpcDialogPage));
        _subscriptions.Add(_connection.Subscribe<NpcDialogClosedEvent>(CloseNpcDialogByServer));
        _subscriptions.Add(_connection.Subscribe<QuestPageShownEvent>(ShowQuestPage));
        _subscriptions.Add(_connection.Subscribe<ServerNoticeReceivedEvent>(ShowServerNotice));
        _subscriptions.Add(_connection.Subscribe<QuestLogListedEvent>(ListQuests));
        _subscriptions.Add(_connection.Subscribe<QuestLogAddedEvent>(AddQuest));
        _subscriptions.Add(_connection.Subscribe<QuestLogStateChangedEvent>(ChangeQuestState));
        _subscriptions.Add(_connection.Subscribe<QuestLogRemovedEvent>(RemoveQuest));
        _subscriptions.Add(_connection.Subscribe<QuestDetailsShownEvent>(ShowQuestDetails));
        _subscriptions.Add(_connection.Subscribe<QuestProgressChangedEvent>(ChangeQuestProgress));

        _floatingOrigin = new FloatingOrigin(WorldRoot);

        EffectRenderer = new EffectRenderer();
        EffectRenderer.Setup(_content.TextureCache, _content.ModelFactory, _content.EffectLibrary,
            _content.TableReader);
        WorldRoot.AddChild(EffectRenderer);

        GameMenu.SwitchCharacterConfirmed += SwitchCharacter;
        GameMenu.LogOutConfirmed += LogOut;
        GameMenu.ExitConfirmed += Exit;

        Hud.InviteAccepted += AcceptInvite;
        Hud.InviteDeclined += DeclineInvite;
        Hud.BagLockRequested += LockBag;
        Hud.BagUnlockRequested += UnlockBag;
        Hud.BagItemMoveRequested += MoveBagItem;
        Hud.BagItemSplitRequested += SplitBagItem;
        Hud.BagSortRequested += SortBag;
        Hud.BagItemUseRequested += UseBagItem;
        Hud.BagItemEquipRequested += EquipBagItem;
        Hud.BagItemEquipToSlotRequested += EquipBagItemToSlot;
        Hud.ItemUnequipRequested += UnequipItem;
        Hud.TemporaryBagItemTakeRequested += TakeTemporaryBagItem;
        Hud.TemporaryBagItemSplitRequested += SplitTemporaryBagItem;
        Hud.TemporaryBagTakeAllRequested += TakeAllTemporaryBagItems;
        Hud.BagItemDeleteRequested += DeleteBagItem;
        Hud.BagItemThrowRequested += ThrowBagItem;
        Hud.NpcDialogCloseRequested += CloseNpcDialog;
        Hud.NpcDialogOptionSelected += index => RunNpcDialogStep(_npcDialog.SelectOption(index));
        Hud.NpcDialogFocusMoveRequested += MoveNpcDialogFocus;
        Hud.NpcDialogFocusedRowSelectRequested += () => RunNpcDialogStep(_npcDialog.SelectFocusedRow());
        Hud.NpcDialogLinkClicked += partIndex =>
            RunNpcDialogStep(_npcDialog.FollowLink(partIndex, Map.Entry.DisplayName, FindAreaIdAt, _linkPlaces));
        Hud.NpcDialogQuestSelected += index => RunNpcDialogStep(_npcDialog.SelectQuest(index));
        Hud.NpcDialogRewardSelected += SelectQuestReward;
        Hud.NpcDialogBackRequested += BackFromQuestPage;
        Hud.NpcDialogQuestPageConfirmed += () => RunNpcDialogStep(_npcDialog.ConfirmQuestPage());
        Hud.QuestSelected += SelectQuest;
        Hud.QuestAbandonConfirmed += questId => _connection.Send(new AbandonQuestCommand(questId));
        Hud.TownRespawnRequested += ReturnToTown;
        Hud.ReviveOfferAnswered += AnswerReviveOffer;

        PlayerDied += ShowDeathPrompt;

        PlayerController.NpcClicked += ClickNpc;
        PlayerController.SceneEventClicked += ClickSceneEvent;
        PlayerController.GroundClicked += CancelWalkRequests;

        LoadingScreen.VisibilityChanged += UpdateHudVisibility;
        LoadingScreen.FadedOut += ShowZoneBanner;

        Map.Setup(_content, EffectRenderer);

        _connection.Send(new SyncTemporaryBagCommand());
        _connection.Send(new SyncQuestLogCommand());

        EnterMap();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (LoadingScreen.Visible || GameMenu.IsLocked)
        {
            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();

            StepBack();
        }
        else if (inputEvent.IsActionPressed(InventoryAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            Hud.ToggleInventory();
        }
        else if (inputEvent.IsActionPressed(QuestLogAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            Hud.ToggleQuestWindow();
        }
    }

    public override void _Process(double delta)
    {
        if (IsStandingInWorld())
        {
            _predictedMotion.Process(delta);
            _floatingOrigin.Recentre(_player.Position);
            _zoneWatcher?.CheckZoneAt(_player.Motion.MapPosition);

            CloseNpcDialogByDistance();
            CloseNpcDialogByTimeout(TimeSpan.FromSeconds(delta));
            RunNpcDialogRequestStep(_npcDialogRequest.Update(ToContractPoint(_player.Motion.MapPosition),
                _player.Motion.IsMoving, FindNpcPosition));
            RunSceneEventRequestStep(_sceneEventRequest.Update(ToContractPoint(_player.Motion.MapPosition),
                _predictedMotion.IsMoving, FindSceneEvent));

            Map.SetStreamingCenter(_player.Position);
            EffectRenderer.Manager.ShowCentre = EffectRenderer.ToLocal(_player.GlobalPosition);
        }
    }

    public override void _ExitTree()
    {
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            ReleaseSubscriptions();
        }
    }

    private string ToEntryFailureText(string mapName, Exception exception)
    {
        return exception switch
        {
            MapNotFoundException => _localizer.Text("world.entry-failed.unknown-map",
                new Dictionary<string, object> { ["map"] = mapName }),
            MapFileNotFoundException missing => _localizer.Text("world.entry-failed.map-not-installed",
                new Dictionary<string, object> { ["map"] = missing.Map.DisplayName }),
            _ => _localizer.Text("world.entry-failed.generic",
                new Dictionary<string, object> { ["map"] = mapName })
        };
    }

    private async void EnterMap()
    {
        var entered = _payload.EnteredMap;

        ShowLoadingScreen(entered.EnterType == EnterType.Carry);

        try
        {
            await SetupSession(_cancellationTokenSource.Token);
            await LoadMap(entered, _cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            FailMapEntry(entered.MapName, exception);
        }
        finally
        {
            _connection.ResumeDrain();
        }
    }

    private async void SwitchMap(MapEnteredEvent entered)
    {
        if (_isLeaving)
        {
            return;
        }

        if (!IsStandingInWorld())
        {
            Log.Warning($"map entry to {entered.MapName} came while the player is not in the world, ignored");

            return;
        }

        var isSameMap = entered.MapName == Map.Entry.Name;

        _connection.PauseDrain();

        try
        {
            Log.Info($"switching from {Map.Entry.Name} to {entered.MapName} by {entered.EnterType}");

            ShowLoadingScreen(!isSameMap);
            ResetWorldState();

            if (isSameMap)
            {
                PlacePlayer(entered);
            }
            else
            {
                ShowTip();
                Map.Clear();

                await LoadMap(entered, _cancellationTokenSource.Token);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            FailMapEntry(entered.MapName, exception);
        }
        finally
        {
            _connection.ResumeDrain();
        }
    }

    private void ReportBeginPlayFailure(BeginPlayFailedEvent failed)
    {
        if (_isLeaving || !IsStandingInWorld())
        {
            return;
        }

        Log.Warning($"map switch refused with code {failed.Code}, staying on {Map.Entry.Name}");

        Hud.ShowNotice(_localizer.Text(ServerErrorText.ToKey(failed.Code)));
    }

    private void ShowLoadingScreen(bool isShown)
    {
        if (isShown)
        {
            LoadingScreen.Show();
        }
        else
        {
            LoadingScreen.Hide();
        }
    }

    private void ResetWorldState()
    {
        _inputGate.IsBlocked = true;

        CloseNpcDialog();
        CancelWalkRequests();

        Hud.CloseWindows();
        Hud.HideZoneBanner();
        GameMenu.Dismiss();

        _deathPrompt.Respawn();
        Hud.ShowDeathPrompt(_deathPrompt);

        PlayerController.Release();
        Camera.Unfollow();

        _predictedMotion = null;
        _walkability = null;
        _player = null;

        UpdateHudVisibility();

        _characterRegistry.RemoveAll();
        _sceneEventRegistry.RemoveAll();
    }

    private void FailMapEntry(string mapName, Exception exception)
    {
        Log.Error($"map {mapName} broke while loading", exception);

        LeaveWorld(ToEntryFailureText(mapName, exception));
    }

    private async Task SetupSession(CancellationToken cancellationToken)
    {
        var tableReader = _content.TableReader;
        _tipTable = await tableReader.ReadTips(cancellationToken);

        ShowTip();

        _characterTable = await tableReader.ReadCharacters(cancellationToken);
        _rigTable = await tableReader.ReadRigs(cancellationToken);
        _itemTable = await tableReader.ReadItems(cancellationToken);
        _refineEffectTable = await tableReader.ReadRefineEffects(cancellationToken);
        _gemTable = await tableReader.ReadGems(cancellationToken);
        _shipTable = await tableReader.ReadShips(cancellationToken);
        _shipPartTable = await tableReader.ReadShipParts(cancellationToken);
        _areaTable = await tableReader.ReadAreas(cancellationToken);
        _sceneEventTable = await tableReader.ReadSceneEvents(cancellationToken);
        var questTable = await tableReader.ReadQuests(cancellationToken);
        _linkPlaces = new LinkPlaceLookup(await tableReader.ReadMaps(cancellationToken),
            await tableReader.ReadNpcs(cancellationToken), _areaTable);

        var jobTable = await tableReader.ReadJobs(cancellationToken);
        var itemTooltipMapper = new ItemTooltipMapper(await tableReader.ReadItemTypes(cancellationToken),
            await tableReader.ReadItemPrefixes(cancellationToken),
            _gemTable, jobTable, _characterTable);

        Hud.Setup(jobTable, _itemTable, itemTooltipMapper, _content.TextureCache, _characterTable,
            _content.ModelFactory, _rigTable, questTable, _localizer);
    }

    private async Task LoadMap(MapEnteredEvent entered, CancellationToken cancellationToken)
    {
        await Map.Load(lookup => lookup.FindByName(entered.MapName), LoadingScreen.ShowStage,
            (mapEntry, mapFile) => ShowDestination(mapEntry, mapFile, entered), cancellationToken);

        var mapGrid = Map.Grid;

        var areaRules = await Task.Run(() => AreaRuleLookup.Build(mapGrid), cancellationToken);
        var zoneLookup = CreateDestinationLookup(Map.Entry, mapGrid, areaRules);

        _destination = zoneLookup.FindAt(ToSpawnPoint(entered));

        // TODO: Pop the Minimap badge and add the chat line on RuleChanged.
        _zoneWatcher = new ZoneWatcher(Map.Entry, mapGrid, zoneLookup);
        _zoneWatcher.AreaAnnounced += ShowAnnouncedZone;

        Nameplates.Setup(Camera, _inputGate, _localizer);

        _characterRegistry = new CharacterRegistry(Characters, Nameplates, _characterTable, _content.ModelFactory,
            _content.TextureCache, _rigTable, _itemTable, _refineEffectTable, _gemTable, _shipTable, _shipPartTable, Map.Grid,
            EffectRenderer);
        _sceneEventRegistry = new SceneEventRegistry(SceneEvents, SceneEventMarkerScene, Map.Grid);

        var player = PlacePlayer(entered);

        await WaitForBody(player, cancellationToken);

        LoadingScreen.Finish();
    }

    private void ShowDestination(MapEntry mapEntry, MapFileReader mapFile, MapEnteredEvent entered)
    {
        var spawnPoint = ToSpawnPoint(entered);
        var spawnChunk = new MapGrid(mapFile.ReadChunkAt((int)Math.Floor(spawnPoint.X),
            (int)Math.Floor(spawnPoint.Y)));

        LoadingScreen.ShowDestination(CreateDestinationLookup(mapEntry, spawnChunk).FindAt(spawnPoint));
    }

    private DestinationLookup CreateDestinationLookup(MapEntry mapEntry, MapGrid mapGrid,
        AreaRuleLookup? areaRules = null)
    {
        return new DestinationLookup(mapEntry, _areaTable, mapGrid, mapName => _localizer.Text(SeaRegionKey,
            new Dictionary<string, object> { ["map"] = mapName }), areaRules);
    }

    private static Vector2 ToSpawnPoint(MapEnteredEvent entered)
    {
        return new Vector2(entered.Character.Position.X, entered.Character.Position.Y);
    }

    private void ShowAnnouncedZone(Destination destination)
    {
        _destination = null;

        Hud.ShowZoneBanner(destination);
    }

    private void ShowZoneBanner()
    {
        if (_destination != null && Map.Entry.ShowsAreaNames)
        {
            Hud.ShowZoneBanner(_destination);
        }
    }

    private Character PlacePlayer(MapEnteredEvent entered)
    {
        _inventory.Load(entered);

        var player = _characterRegistry.Add(entered.Character, entered.Character);

        Map.SetStreamingCenter(player.Position);

        var walkability = new Walkability(Map.Grid, player.State.ControlType, player.Entry.Movement.Terrain);

        _predictedMotion = new PredictedMotion(player, _connection, new Pathfinder(walkability));
        _walkability = walkability;
        _player = player;

        Camera.Follow(player, _inputGate, _worldCursorService);

        PlayerController.Setup(Camera, WorldRoot, Map.Grid, _predictedMotion, _inputGate,
            new CharacterPicker(_characterRegistry, player.State.WorldId),
            new SceneEventPicker(_sceneEventRegistry, player.IsBoat), _worldCursorService);

        Hud.SetPlayer(player.State);
        RefreshInventory();
        RefreshQuestLog();

        UpdateHudVisibility();
        UpdateInputGate();

        Log.Info($"entered {Map.Entry.DisplayName} ({Map.Entry.Name}) at ({entered.Character.Position.X} m, "
                 + $"{entered.Character.Position.Y} m) facing {entered.Character.Angle} as {entered.Character.Name}, "
                 + $"standing at {player.Position}");

        return player;
    }

    private static async Task WaitForBody(Character character, CancellationToken cancellationToken)
    {
        if (character.IsBodyShown)
        {
            return;
        }

        var shown = new TaskCompletionSource();

        character.BodyShown += () => shown.TrySetResult();

        await using var registration = cancellationToken.Register(() => shown.TrySetCanceled(cancellationToken));

        await shown.Task;
    }

    private void ShowTip()
    {
        if (_tipTable.Count > 0)
        {
            LoadingScreen.ShowTip(_tipTable.ElementAt(Random.Shared.Next(_tipTable.Count)).Text);
        }
    }

    private void AddSeenCharacter(CharacterAppearedEvent appeared)
    {
        var worldId = appeared.Character.WorldId;

        if (!IsStandingInWorld() || IsOwnCharacter(worldId))
        {
            return;
        }

        _characterRegistry.Remove(worldId);
        _characterRegistry.Add(appeared.Character, _player.State);
    }

    private void RemoveCharacter(CharacterDisappearedEvent disappeared)
    {
        if (IsStandingInWorld() && !IsOwnCharacter(disappeared.WorldId))
        {
            _characterRegistry.Remove(disappeared.WorldId);
        }
    }

    private void AddGroundItem(GroundItemAppearedEvent appeared)
    {
        // TODO: Show ground items with no scene event, such as loot and thrown items.
        if (!IsStandingInWorld() || appeared.SceneEvent is not { } sceneEvent)
        {
            return;
        }

        if (!_sceneEventTable.TryGetById(sceneEvent.Id, out var entry))
        {
            Log.Warning($"ground item {appeared.WorldId} has scene event {sceneEvent.Id}, which the scene event "
                        + "table does not have, ignored");

            return;
        }

        _sceneEventRegistry.Add(new SceneEventSpot(appeared.WorldId, appeared.Handle, appeared.Position, entry),
            sceneEvent.Name);
    }

    private void RemoveGroundItem(GroundItemDisappearedEvent disappeared)
    {
        if (IsStandingInWorld())
        {
            _sceneEventRegistry.Remove(disappeared.WorldId);
        }
    }

    private void FollowCharacter(CharacterMovedEvent moved)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (IsOwnCharacter(moved.WorldId))
        {
            _predictedMotion.Correct(moved.Points[^1], moved.MoveState);
        }
        else
        {
            _characterRegistry.Follow(moved.WorldId, moved.Points, moved.MoveState);
        }
    }

    private void RecoverFromFailedAction(ActionFailedEvent failed)
    {
        if (IsStandingInWorld() && IsOwnCharacter(failed.WorldId))
        {
            _predictedMotion.RecoverFromFailedAction(failed.Reason);
        }
    }

    private void ChangePreMoveTime(PreMoveTimeChangedEvent changed)
    {
        if (IsStandingInWorld())
        {
            _predictedMotion.PreMoveTime = (float)TimeSpan.FromMilliseconds(changed.Milliseconds).TotalSeconds;
        }
    }

    private void ChangeAttributes(CharacterAttributesChangedEvent changed)
    {
        if (IsStandingInWorld())
        {
            ChangeCharacterAttributes(changed.WorldId, changed.Attributes);
        }
    }

    private Character? ChangeCharacterAttributes(uint worldId, ChangedAttributes attributes)
    {
        var character = _characterRegistry.Find(worldId);

        if (character == null)
        {
            return null;
        }

        character.ChangeAttributes(attributes);

        if (character == _player)
        {
            Hud.SetPlayer(character.State);
        }

        if (attributes.MoveSpeed is { } moveSpeed)
        {
            ChangeSpeed(character, moveSpeed);
        }

        return character;
    }

    private void ChangeSpeed(Character character, float moveSpeed)
    {
        if (character == _player)
        {
            _predictedMotion!.ChangeSpeed(moveSpeed);
        }
        else
        {
            character.Motion.ChangeSpeed(moveSpeed);
        }
    }

    private void ApplyHit(CharacterHitEvent hit)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        ApplyHitResult(hit.WorldId, hit.Target, hit);

        if (hit.Source is { } source)
        {
            ApplyHitResult(hit.SourceId, source, hit);
        }
    }

    private void ApplyHitResult(uint worldId, HitResult result, CharacterHitEvent hit)
    {
        var character = ChangeCharacterAttributes(worldId, result.Attributes);

        if (result.Attributes.Health is { } health && _party.ChangeHealth(worldId, health))
        {
            RefreshParty();
        }

        // TODO: The GM kill Hp_Endure_Dmg sets the HP to 0 with no die hit, so the player does not die here (finding 24
        // in docs/protocol/README.md). Add a GM kill on the server that calls SetDie, then check the death window live.
        if (!result.IsDead || character is not { IsDead: false })
        {
            return;
        }

        character.Die();

        if (character == _player)
        {
            Log.Info($"main character died: {_player.State.Name} in the hit of {hit.SourceId} on {hit.WorldId} "
                     + $"with skill {hit.SkillId}");
            EmitSignal(SignalName.PlayerDied);
        }
    }

    // TODO: Close the trade windows and the ship window when the player dies, once the client has them.
    private void ShowDeathPrompt()
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        CloseNpcDialog();
        CancelWalkRequests();
        PlayerController.Release();

        _deathPrompt.Die(Map.Entry.Name, _player.IsBoat);
        Hud.ShowDeathPrompt(_deathPrompt);
    }

    private void ShowReviveOffer(ReviveOfferedEvent offered)
    {
        Log.Info($"revive offer {offered.Choice} for {offered.WorldId}: {offered.Text}");

        _deathPrompt.ReceiveOffer(offered.Text, offered.Choice);
        Hud.ShowDeathPrompt(_deathPrompt);
    }

    private void ReturnToTown()
    {
        SendRespawnChoice(_deathPrompt.ReturnToTown());
    }

    private void AnswerReviveOffer(bool isAccepted)
    {
        SendRespawnChoice(_deathPrompt.AnswerOffer(isAccepted));
    }

    private void SendRespawnChoice(ChooseRespawnCommand? command)
    {
        if (command != null)
        {
            _connection.Send(command);
        }

        Hud.ShowDeathPrompt(_deathPrompt);
    }

    private void ChangeLook(CharacterLookChangedEvent changed)
    {
        _inventory.ChangeEquipment(changed);
        RefreshInventory();

        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeLook(changed.Look);

        if (IsOwnCharacter(changed.WorldId))
        {
            Hud.SetPlayer(_player.State);
        }
    }

    private void ChangeFairyCondition(FairyConditionChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeFairyCondition(changed.ItemId, changed.Stamina, changed.Growth);

        if (IsOwnCharacter(changed.WorldId))
        {
            Hud.SetPlayer(_player.State);
        }
    }

    private void ChangeShipLook(ShipLookChangedEvent changed)
    {
        if (IsStandingInWorld())
        {
            _characterRegistry.Find(changed.WorldId)?.ChangeShipLook(changed.Look);
        }
    }

    private void ChangeTeamLeader(CharacterTeamLeaderChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeTeamLeader(changed.TeamLeaderId);

        if (IsOwnCharacter(changed.WorldId))
        {
            _characterRegistry.ChangePlayer(_player.State);
        }
    }

    private void ChangeParty(PartyChangedEvent changed)
    {
        _party.ChangeMembers(changed);
        RefreshParty();
    }

    private void ChangePartyMemberVitals(PartyMemberVitalsChangedEvent changed)
    {
        _party.ChangeVitals(changed);
        RefreshParty();
    }

    private void RefreshParty()
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        Hud.ShowParty(_party.Members, _party.IsPlayerLeader);
    }

    private void ChangeBag(BagChangedEvent changed)
    {
        if (_inventory.ChangeBag(changed) is { } nextSortMove)
        {
            _connection.Send(nextSortMove);
        }

        RefreshInventory();
    }

    private void ChangeTemporaryBag(TemporaryBagChangedEvent changed)
    {
        _inventory.ChangeTemporaryBag(changed);
        RefreshInventory();
    }

    private void ChangeBagLock(BagLockReportedEvent reported)
    {
        var result = _inventory.ChangeBagLock(reported);

        RefreshInventory();

        if (result == BagLockResult.CodeRejected)
        {
            Hud.RejectBagUnlockCode();
        }
    }

    private void LockBag()
    {
        _connection.Send(_inventory.LockBag());
    }

    private void UnlockBag(string code)
    {
        _connection.Send(_inventory.UnlockBag(code));
        RefreshInventory();
    }

    private void MoveBagItem(int source, int destination)
    {
        if (_inventory.MoveBagItem(source, destination) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SplitBagItem(int source, int count, int destination)
    {
        if (_inventory.SplitBagItem(source, count, destination) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SortBag(int key)
    {
        if (_inventory.SortBag((BagSortKey)key, _itemTable) is { } command)
        {
            _connection.Send(command);
            RefreshInventory();
        }
    }

    private void UseBagItem(int source)
    {
        if (_inventory.UseBagItem(source, _itemTable, DateTime.UtcNow) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void EquipBagItem(int source)
    {
        if (_inventory.EquipBagItem(source, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void EquipBagItemToSlot(int source, int slot)
    {
        if (_inventory.EquipBagItem(source, (EquipmentSlot)slot, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void UnequipItem(int slot, int destination)
    {
        if (_inventory.UnequipItem((EquipmentSlot)slot, destination) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void TakeTemporaryBagItem(int source, int destination)
    {
        if (_inventory.TakeTemporaryBagItem(source, destination, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SplitTemporaryBagItem(int source, int count, int destination)
    {
        if (_inventory.SplitTemporaryBagItem(source, count, destination, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void TakeAllTemporaryBagItems()
    {
        foreach (var command in _inventory.TakeAllTemporaryBagItems())
        {
            _connection.Send(command);
        }
    }

    private void DeleteBagItem(int source)
    {
        if (_inventory.DeleteBagItem(source, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void ThrowBagItem(int source, int count)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var dropPosition = ToContractPoint(_player.Motion.MapPosition);

        if (_inventory.ThrowBagItem(source, count, dropPosition, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void ReportItemActionFailure(ItemActionFailedEvent failed)
    {
        _inventory.FailItemAction();
        Hud.ShowItemActionFailure(failed.Failure);
        RefreshInventory();
    }

    private void RefreshInventory()
    {
        if (IsStandingInWorld())
        {
            Hud.ShowInventory(_inventory);
        }
    }

    private void HandleInvited(PartyInvitedEvent invited)
    {
        _partyInviteQueue.AddInvite(invited.InviterId, invited.InviterName, DateTime.UtcNow);
        RefreshInvites();
    }

    private void HandleInviteEnded(PartyInviteEndedEvent ended)
    {
        _partyInviteQueue.RemoveInvite(ended.InviterId);
        RefreshInvites();
    }

    private void RefreshInvites()
    {
        Hud.ShowInvites(_partyInviteQueue.Invites);
    }

    private void AcceptInvite(uint inviterId)
    {
        _connection.Send(new AcceptInviteCommand(inviterId));
        _partyInviteQueue.RemoveInvite(inviterId);
        RefreshInvites();
    }

    private void DeclineInvite(uint inviterId)
    {
        _connection.Send(new DeclineInviteCommand(inviterId));
        _partyInviteQueue.RemoveInvite(inviterId);
        RefreshInvites();
    }

    private void ClickNpc(uint npcId)
    {
        if (IsStandingInWorld() && _characterRegistry.Find(npcId) is { } npc)
        {
            _sceneEventRequest.Cancel();
            RunNpcDialogRequestStep(_npcDialogRequest.Start(npcId, ToContractPoint(_player.Motion.MapPosition),
                ToContractPoint(npc.Motion.MapPosition)));
        }
    }

    private void ClickSceneEvent(uint worldId)
    {
        if (!IsStandingInWorld() || !_sceneEventRegistry.TryGetById(worldId, out var spot))
        {
            return;
        }

        _npcDialogRequest.Cancel();

        RunSceneEventRequestStep(_sceneEventRequest.Start(_player.State.WorldId, spot,
            ToContractPoint(_player.Motion.MapPosition), _player.IsBoat, _predictedMotion.IsMoving));
    }

    // TODO: Play the trigger effect and sound of the scene event entry, once the client renders effects.
    private void RunSceneEventRequestStep(SceneEventRequestStep step)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (step.Trigger is { } trigger)
        {
            _connection.Send(trigger);
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveToReachable(ToMapPoint(walkTarget));
        }
    }

    private void CancelWalkRequests()
    {
        _npcDialogRequest.Cancel();
        _sceneEventRequest.Cancel();
    }

    private void ShowNpcDialogPage(NpcDialogPageShownEvent shown)
    {
        var npcName = IsStandingInWorld() ? _characterRegistry.Find(shown.NpcId)?.State.Name : null;

        _npcDialog.ShowPage(shown, npcName ?? string.Empty);
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void ShowQuestPage(QuestPageShownEvent shown)
    {
        if (_npcDialog.ShowQuestPage(shown))
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void SelectQuestReward(int index)
    {
        if (_npcDialog.SelectReward(index))
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void BackFromQuestPage()
    {
        if (_npcDialog.Back())
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void ShowServerNotice(ServerNoticeReceivedEvent received)
    {
        Hud.ShowNotice(received.Text);

        if (_npcDialog.StopWaiting())
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void ListQuests(QuestLogListedEvent listed)
    {
        foreach (var command in _questLog.List(listed))
        {
            _connection.Send(command);
        }

        RefreshQuestLog();
    }

    private void AddQuest(QuestLogAddedEvent added)
    {
        _connection.Send(_questLog.Add(added));
        RefreshQuestLog();
    }

    private void ChangeQuestState(QuestLogStateChangedEvent changed)
    {
        if (_questLog.ChangeState(changed))
        {
            RefreshQuestLog();
        }
    }

    private void RemoveQuest(QuestLogRemovedEvent removed)
    {
        _questLog.Remove(removed);
        RefreshQuestLog();
    }

    private void ShowQuestDetails(QuestDetailsShownEvent shown)
    {
        if (_questLog.SetDetails(shown))
        {
            RefreshQuestLog();
        }
    }

    private void ChangeQuestProgress(QuestProgressChangedEvent changed)
    {
        var changes = _questLog.ApplyProgress(changed);

        if (changes.Count == 0 || !IsStandingInWorld())
        {
            return;
        }

        RefreshQuestLog();
        Hud.FlashQuestProgress(changes);
    }

    private void SelectQuest(int questId)
    {
        if (_questLog.Select(questId) is { } command)
        {
            _connection.Send(command);
            RefreshQuestLog();
        }
    }

    private void RefreshQuestLog()
    {
        if (IsStandingInWorld())
        {
            Hud.SetQuestLog(_questLog);
        }
    }

    private void CloseNpcDialogByServer(NpcDialogClosedEvent closed)
    {
        _npcDialog.CloseByServer(closed);
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void CloseNpcDialog()
    {
        _npcDialog.Close();
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void CloseNpcDialogByDistance()
    {
        if (IsStandingInWorld() && _npcDialog.CloseByDistance(ToContractPoint(_player.Motion.MapPosition),
                FindNpcPosition(_npcDialog.NpcId)))
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void CloseNpcDialogByTimeout(TimeSpan elapsed)
    {
        if (_npcDialog.CloseByTimeout(elapsed))
        {
            Hud.ShowNpcDialog(_npcDialog);
        }
    }

    private void MoveNpcDialogFocus(int step)
    {
        _npcDialog.MoveFocus(step);
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void RunNpcDialogStep(NpcDialogStep step)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (step.Command is { } command)
        {
            _connection.Send(command);
        }

        if (step.PageRequest is { } pageRequest)
        {
            _connection.Send(pageRequest);
        }

        if (step.IsDialogChanged)
        {
            Hud.ShowNpcDialog(_npcDialog);
        }

        if (step.AddressToConfirm is { } address)
        {
            Hud.ConfirmNpcDialogAddress(address);
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _npcDialogRequest.Cancel();
            _predictedMotion.MoveToReachable(ToMapPoint(walkTarget));
        }
    }

    private void RunNpcDialogRequestStep(NpcDialogRequestStep step)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (step.Request is { } request)
        {
            _connection.Send(request);
        }

        if (step.FaceTarget is { } faceTarget)
        {
            _player.Motion.FaceToward(ToMapPoint(faceTarget));
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveTo(ToMapPoint(walkTarget));
        }
    }

    private System.Numerics.Vector2? FindNpcPosition(uint npcId)
    {
        return _characterRegistry.Find(npcId) is { } npc ? ToContractPoint(npc.Motion.MapPosition) : null;
    }

    private SceneEventSpot? FindSceneEvent(uint worldId)
    {
        return _sceneEventRegistry.TryGetById(worldId, out var spot) ? spot : null;
    }

    private int FindAreaIdAt(System.Numerics.Vector2 mapPoint)
    {
        return Map.Grid.IslandAt((int)Math.Floor(mapPoint.X), (int)Math.Floor(mapPoint.Y));
    }

    private static System.Numerics.Vector2 ToContractPoint(Vector2 mapPoint)
    {
        return new System.Numerics.Vector2(mapPoint.X, mapPoint.Y);
    }

    private static Vector2 ToMapPoint(System.Numerics.Vector2 contractPoint)
    {
        return new Vector2(contractPoint.X, contractPoint.Y);
    }

    [MemberNotNullWhen(true, nameof(_player), nameof(_predictedMotion))]
    private bool IsStandingInWorld()
    {
        return _player != null && _predictedMotion != null;
    }

    private void UpdateHudVisibility()
    {
        Hud.Visible = IsStandingInWorld() && !LoadingScreen.Visible;
    }

    private bool IsOwnCharacter(uint worldId)
    {
        return worldId == _player!.State.WorldId;
    }

    private void StepBack()
    {
        // TODO: the top open window closes first, once the world has more than one window.
        if (GameMenu.IsConfirming)
        {
            GameMenu.CancelConfirm();
        }
        else if (GameMenu.IsOpen)
        {
            GameMenu.Dismiss();
        }
        else if (Hud.IsNpcDialogOpen && _npcDialog.QuestPage != null)
        {
            BackFromQuestPage();
        }
        else if (Hud.IsNpcDialogOpen)
        {
            CloseNpcDialog();
        }
        else if (Hud.IsQuestWindowOpen)
        {
            Hud.CloseQuestWindow();
        }
        else if (Hud.IsInventoryOpen)
        {
            Hud.CloseInventory();
        }
        else
        {
            GameMenu.Open();
        }

        UpdateInputGate();
    }

    private void UpdateInputGate()
    {
        _inputGate.IsBlocked = GameMenu.IsOpen || !IsStandingInWorld();
    }

    private void LogOut()
    {
        _router.LeaveServer();
    }

    private void Exit()
    {
        var tree = GetTree();

        _router.LeaveServer();

        tree.Quit();
    }

    private void SwitchCharacter()
    {
        LoadingScreen.Return();

        EndPlay();
    }

    private void LeaveWorld(string entryFailureText)
    {
        _entryFailureText = entryFailureText;

        LoadingScreen.Fail();

        EndPlay();
    }

    private void EndPlay()
    {
        _isLeaving = true;
        _inputGate.IsBlocked = true;

        Map.Clear();

        _connection.Send(new EndPlayCommand());
    }

    private void ReturnToCharacterSelect(PlayEndedEvent ended)
    {
        _router.GoToCharacterSelect(
            new CharacterSelectPayload(ended.Characters, ended.SlotCap, HasSecurityCode: true, _entryFailureText));
    }

    private void ReportEndPlayFailure(EndPlayFailedEvent failed)
    {
        Log.Warning($"end play failed with code {failed.Code}");

        var refusal = _localizer.Text(ServerErrorText.ToKey(failed.Code));

        _router.LeaveServer(_entryFailureText == null ? refusal : $"{_entryFailureText}\n{refusal}");
    }

    private void ReleaseSubscriptions()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }
}
