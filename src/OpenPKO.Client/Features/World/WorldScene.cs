using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Features.Camera;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Features.Craft;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Friends;
using OpenPKO.Client.Features.GroundItems;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.SeaTrade;
using OpenPKO.Client.Features.BlackMarket;
using OpenPKO.Client.Features.Bank;
using OpenPKO.Client.Features.Blacksmith;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Features.Poses;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Features.Respawn;
using OpenPKO.Client.Features.SceneEvents;
using OpenPKO.Client.Features.Settings;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Ships.Events;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Client.Messages.Chat.Events;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Craft.Events;
using OpenPKO.Client.Messages.Friends.Events;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Messages.Events;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Inventory.Events;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.NpcShop.Events;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.Messages.SeaTrade.Events;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Client.Messages.Bank.Events;
using OpenPKO.Client.Messages.BlackMarket.Events;
using OpenPKO.Client.Messages.Storage.Data;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.Messages.Forge.Events;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Party.Data;
using OpenPKO.Client.Messages.Party.Events;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Client.Messages.Repair.Events;
using OpenPKO.Client.Messages.Trade.Events;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Stall.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.World;

public partial class WorldScene : Node
{
    private const string SeaRegionKey = "world.sea-region";

    private const string NotInGuildKey = "guild.not-in-guild";

    private const float AnchorTolerance = 0.05f;

    private const int CriticalEffectId = 130;

    private const int LevelUpEffectId = 132;

    private const int ForgeSuccessEffectId = 345;

    private const int ForgeFailureEffectId = 346;

    private const float MinArcDistance = 0.5f;

    private const int ArcDistanceSteps = 15;

    private const float ArcDistanceStep = 0.1f;

    private const int PartyInviteLevel = 8;

    private const int ScaledExperienceLevel = 80;

    private const long ScaledExperienceThreshold = 2_425_349_810;

    private const long ExperienceScale = 50;

    private static readonly StringName SettingsWindowAction = "settings";

    private static readonly StringName RestAction = "rest";

    private static readonly StringName PickUpAllAction = "pick_up_all";

    private static readonly StringName AutoPickAction = "auto_pick";

    private static readonly StringName StallSignsAction = "stall_signs";

    private readonly CancellationTokenSource _cancellationTokenSource = new CancellationTokenSource();

    private readonly List<IDisposable> _subscriptions = [];

    private readonly List<MapCharacter> _mapCharacters = [];

    private readonly InputGate _inputGate = new InputGate();

    private readonly InviteQueue _inviteQueue = new();

    private readonly NpcDialog _npcDialog = new();

    private readonly NpcDialogRequest _npcDialogRequest = new();

    private readonly NpcShopSession _npcShop = new();

    private readonly SeaTradeSession _seaTrade = new();

    private readonly BlackMarketSession _blackMarket = new();

    private readonly BlacksmithSession _blacksmith = new();

    private readonly CraftSession _craft = new();

    private TradeSession _tradeSession = null!;

    private readonly TradeRequest _tradeRequest = new();

    private readonly StallSetup _stallSetup = new();

    private readonly StallView _stallView = new();

    private readonly BankSession _bank = new();

    private CastCheck? _castCheck;

    private readonly StallRequest _stallRequest = new();

    private NameFilterTable _nameFilterTable = null!;

    private readonly QuestLog _questLog = new();

    private readonly GuildMemberList _guildMembers = new();

    private readonly GuildList _guildList = new();

    private GuildWar? _guildWar;

    private readonly SceneEventRequest _sceneEventRequest = new();

    private readonly DeathPrompt _deathPrompt = new();

    private readonly SkillBag _skillBag = new();

    private MainCharacterPose _mainCharacterPose = null!;

    private PartyManager _party = null!;

    private Vault _vault = null!;

    private GmList _gmList = null!;

    private BlockList _blockList = null!;

    private ChatLog _chat = null!;

    private SystemFeed _systemFeed = null!;

    private CharacterInventory _inventory = null!;

    private CharacterTable _characterTable = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private uint _talkedNpcId;

    private RefineEffectTable _refineEffectTable = null!;

    private GemTable _gemTable = null!;

    private ShipTable _shipTable = null!;

    private ShipPartTable _shipPartTable = null!;

    private AreaTable _areaTable = null!;

    private NpcTable _npcTable = null!;

    private SpawnAreaTable _spawnAreaTable = null!;

    private MonsterListTable _monsterListTable = null!;

    private SceneEventTable _sceneEventTable = null!;

    private SkillTable _skillTable = null!;

    private SkillStateTable _skillStateTable = null!;

    private AreaStateLook _areaStateLook = null!;

    private Hotbar _hotbar = null!;

    private HitQueue _hitQueue = null!;

    private StateListQueue _stateListQueue = null!;

    private Session _session = null!;

    private IServerConnection _connection = null!;

    private ServerContent _content = null!;

    private SceneRouter _router = null!;

    private IRandomSource _random = null!;

    private WorldPayload _payload = null!;

    private WorldCursorService _worldCursorService = null!;

    private Localizer _localizer = null!;

    private ClientSettings _settings = null!;

    private AudioSystem _audio = null!;

    private FloatingOrigin _floatingOrigin = null!;

    private CharacterRegistry _characterRegistry = null!;

    private BossWatch? _bossWatch;

    private SceneEventRegistry _sceneEventRegistry = null!;

    private PositionalSound _positionalSound = null!;

    private Character? _player;

    private Character? _ship;

    private readonly HashSet<Character> _highlightedCharacters = [];

    private readonly List<Character> _markedCharacters = [];

    private MainCharacterSwitch? _mainCharacterSwitch;

    private IReadOnlyList<CharacterState> _ownShips = [];

    private ShipBuildDraft? _shipBuild;

    private readonly ShipCargoRegistry _shipCargo = new();

    private PredictedMotion? _predictedMotion;

    private Navigator? _navigator;

    private FollowController? _followController;

    private StateRestrictions? _stateRestrictions;

    private bool _canMainCharacterWalk;

    private Walkability? _walkability;

    private LinkPlaceLookup _linkPlaces = null!;

    private QuestProgressAnnouncer _questProgressAnnouncer = null!;

    private QuestPins _questPins = null!;

    private string _serverAddress = string.Empty;

    private string? _entryFailureText;

    private TipTable _tipTable = null!;

    private Destination? _destination;

    private ZoneWatcher? _zoneWatcher;

    private bool _isInFightZone;

    private bool _isLeaving;

    private bool _canParty;

    private FightKind? _askedFightKind;

    [Signal]
    public delegate void PlayerDiedEventHandler();

    [Export] public Node3D WorldRoot { get; set; } = null!;

    [Export] public Map Map { get; set; } = null!;

    [Export] public FollowCamera Camera { get; set; } = null!;

    [Export] public Node3D Characters { get; set; } = null!;

    [Export] public PlayerController PlayerController { get; set; } = null!;

    [Export] public PlayerAttack PlayerAttack { get; set; } = null!;

    [Export] public FollowRing FollowRing { get; set; } = null!;

    [Export] public NameplateLayer Nameplates { get; set; } = null!;

    [Export] public SpeechBubbleLayer SpeechBubbles { get; set; } = null!;

    [Export] public Node3D SceneEvents { get; set; } = null!;

    [Export] public GroundItemSpawner GroundItems { get; set; } = null!;

    [Export] public GroundItemCollector GroundItemCollector { get; set; } = null!;

    [Export] public PackedScene SceneEventMarkerScene { get; set; } = null!;

    [Export] public HudScreen Hud { get; set; } = null!;

    [Export] public LoadingScreen LoadingScreen { get; set; } = null!;

    [Export] public GameMenu GameMenu { get; set; } = null!;

    [Export] public SettingsWindow SettingsWindow { get; set; } = null!;

    [Export] public double HitWaitLimit { get; set; } = 1.5;

    public Character? Player => _player;

    public SkillBag SkillBag => _skillBag;

    public Walkability? Walkability => _walkability;

    public CharacterRegistry CharacterRegistry => _characterRegistry;

    public EffectRenderer EffectRenderer { get; private set; } = null!;

    public EffectLibrary EffectLibrary => _content.EffectLibrary;

    public void Setup(Session session, IServerConnection connection, ServerContent content,
        SceneRouter router, WorldPayload payload, WorldCursorService worldCursorService, Localizer localizer,
        ClientSettings settings, MainWindow mainWindow, ActiveTheme activeTheme, IRandomSource random,
        string serverFolderPath, AudioSystem audio)
    {
        _session = session;
        _connection = connection;
        _content = content;
        _router = router;
        _payload = payload;
        _worldCursorService = worldCursorService;
        _localizer = localizer;
        _settings = settings;
        _random = random;
        _audio = audio;
        _serverAddress = session.CurrentServer?.Address ?? string.Empty;
        _questPins = new QuestPins(settings.IsQuestAutoPinOn(_serverAddress),
            settings.FindPinnedQuestIds(_serverAddress, payload.EnteredMap.Character.Name));
        _party = new PartyManager(payload.EnteredMap.Character.WorldId);
        _vault = new Vault(_guildMembers, payload.EnteredMap.Character.WorldId, TimeProvider.System);
        _tradeSession = new TradeSession(_inviteQueue);
        _gmList = new GmList();
        _blockList = new BlockList(Path.Combine(serverFolderPath, BlockList.FileName));
        _chat = new ChatLog(payload.EnteredMap.Character.Name, _blockList);
        _systemFeed = new SystemFeed(_chat, localizer);
        _inventory = new CharacterInventory(payload.EnteredMap);

        LoadingScreen.Setup(localizer);
        GameMenu.Setup(localizer);
        SettingsWindow.Setup(settings, mainWindow, activeTheme, localizer);
    }

    public override void _Ready()
    {
        _hitQueue = new HitQueue(TimeProvider.System, TimeSpan.FromSeconds(HitWaitLimit));
        _stateListQueue = new StateListQueue(_hitQueue);

        _settings.MountsShownChanged += ChangeMountsShown;
        _settings.ShadowQualityChanged += ChangeShadows;
        ChangeShadows();
        _subscriptions.Add(_connection.Subscribe<PlayEndedEvent>(ReturnToCharacterSelect));
        _subscriptions.Add(_connection.Subscribe<EndPlayFailedEvent>(ReportEndPlayFailure));
        _subscriptions.Add(_connection.Subscribe<MapEnteredEvent>(SwitchMap));
        _subscriptions.Add(_connection.Subscribe<BeginPlayFailedEvent>(ReportBeginPlayFailure));
        _subscriptions.Add(_connection.Subscribe<CharacterAppearedEvent>(AddSeenCharacter));
        _subscriptions.Add(_connection.Subscribe<CharacterDisappearedEvent>(RemoveCharacter));
        _subscriptions.Add(_connection.Subscribe<CharacterMovedEvent>(MoveCharacter));
        _subscriptions.Add(_connection.Subscribe<CharacterRestChangedEvent>(ChangeRest));
        _subscriptions.Add(_connection.Subscribe<CharacterPostureChangedEvent>(ChangePosture));
        _subscriptions.Add(_connection.Subscribe<MainCharacterChangedEvent>(ChangeMainCharacter));
        _subscriptions.Add(_connection.Subscribe<DockListShownEvent>(ShowDockList));
        _subscriptions.Add(_connection.Subscribe<GroundItemAppearedEvent>(AddGroundItem));
        _subscriptions.Add(_connection.Subscribe<GroundItemDisappearedEvent>(RemoveGroundItem));
        _subscriptions.Add(_connection.Subscribe<AreaStatesChangedEvent>(ChangeAreaStates));
        _subscriptions.Add(_connection.Subscribe<ActionFailedEvent>(RecoverFromFailedAction));
        _subscriptions.Add(_connection.Subscribe<PreMoveTimeChangedEvent>(ChangePreMoveTime));
        _subscriptions.Add(_connection.Subscribe<DropRateReportedEvent>(reported => Hud.SetDropRate(reported.Rate)));
        _subscriptions.Add(_connection.Subscribe<ExperienceRateReportedEvent>(reported =>
            Hud.SetExperienceRate(reported.Rate)));
        _subscriptions.Add(_connection.Subscribe<CharacterAttributesChangedEvent>(ChangeAttributes));
        _subscriptions.Add(_connection.Subscribe<CharacterCastEvent>(FollowCast));
        _subscriptions.Add(_connection.Subscribe<CharacterHitEvent>(ApplyHit));
        _subscriptions.Add(_connection.Subscribe<SkillStatesChangedEvent>(changed =>
            QueueStateList(changed.WorldId, changed.States, SkillStateListType.Full)));
        _subscriptions.Add(_connection.Subscribe<SkillBagChangedEvent>(ChangeSkillBag));
        _subscriptions.Add(_connection.Subscribe<ReviveOfferedEvent>(ShowReviveOffer));
        _subscriptions.Add(_connection.Subscribe<CharacterLookChangedEvent>(ChangeLook));
        _subscriptions.Add(_connection.Subscribe<FairyConditionChangedEvent>(ChangeFairyCondition));
        _subscriptions.Add(_connection.Subscribe<ShipLookChangedEvent>(ChangeShipLook));
        _subscriptions.Add(_connection.Subscribe<PartyInvitedEvent>(HandleInvited));
        _subscriptions.Add(_connection.Subscribe<PartyInviteEndedEvent>(HandleInviteEnded));
        _subscriptions.Add(_connection.Subscribe<PartyChangedEvent>(ChangeParty));
        _subscriptions.Add(_connection.Subscribe<PartyMemberVitalsChangedEvent>(ChangePartyMemberVitals));
        _subscriptions.Add(_connection.Subscribe<GmListReceivedEvent>(received => _gmList.Replace(received.Members)));
        _subscriptions.Add(_connection.Subscribe<GmLoggedInEvent>(AddLoggedInGm));
        _subscriptions.Add(_connection.Subscribe<GmLoggedOutEvent>(RemoveLoggedOutGm));
        _subscriptions.Add(_connection.Subscribe<GmOnlineStateChangedEvent>(ChangeGmOnlineState));
        _subscriptions.Add(_connection.Subscribe<CharacterTeamLeaderChangedEvent>(ChangeTeamLeader));
        _subscriptions.Add(_connection.Subscribe<PlayerKillingChangedEvent>(ChangePlayerKilling));
        _subscriptions.Add(_connection.Subscribe<SideChangedEvent>(ChangeSide));
        _subscriptions.Add(_connection.Subscribe<ItemUsedEvent>(PlayUseEffects));
        _subscriptions.Add(_connection.Subscribe<CharacterEffectStartedEvent>(PlayCharacterEffect));
        _subscriptions.Add(_connection.Subscribe<CharacterGuildChangedEvent>(ChangeGuild));
        _subscriptions.Add(_connection.Subscribe<GuildMemberPageReceivedEvent>(listed =>
            RefreshGuildWindowIf(_guildMembers.ReceivePage(listed))));
        _subscriptions.Add(_connection.Subscribe<GuildMemberAddedEvent>(added =>
            RefreshGuildWindowIf(_guildMembers.Add(added.Member))));
        _subscriptions.Add(_connection.Subscribe<GuildMemberRemovedEvent>(removed =>
            RefreshGuildWindowIf(_guildMembers.Remove(removed.CharacterId))));
        _subscriptions.Add(_connection.Subscribe<GuildMemberOnlineChangedEvent>(changed =>
            RefreshGuildWindowIf(_guildMembers.ChangeOnline(changed.CharacterId, changed.IsOnline))));
        _subscriptions.Add(_connection.Subscribe<GuildMemberPermissionChangedEvent>(changed =>
            RefreshGuildWindowIf(_guildMembers.ChangePermission(changed.CharacterId, changed.Permission))));
        _subscriptions.Add(_connection.Subscribe<GuildStoppedEvent>(StopGuild));
        _subscriptions.Add(_connection.Subscribe<GuildDetailsReceivedEvent>(listed =>
            Hud.ShowGuildWindow(listed.Guild, listed.Applicants, _guildMembers,
                _payload.EnteredMap.Character.WorldId, _vault, _inventory)));
        _subscriptions.Add(_connection.Subscribe<VaultChangedEvent>(ChangeVault));
        _subscriptions.Add(_connection.Subscribe<VaultGoldChangedEvent>(ChangeVaultGold));
        _subscriptions.Add(_connection.Subscribe<VaultLogReceivedEvent>(ReceiveVaultLog));
        _subscriptions.Add(_connection.Subscribe<VaultLogPageReceivedEvent>(ReceiveVaultLogPage));
        _subscriptions.Add(_connection.Subscribe<GuildNameRequestedEvent>(_ => Hud.OpenGuildCreate()));
        _subscriptions.Add(_connection.Subscribe<GuildListPageReceivedEvent>(ReceiveGuildListPage));
        _subscriptions.Add(_connection.Subscribe<GuildWarRanksReceivedEvent>(ShowGuildWar));
        _subscriptions.Add(_connection.Subscribe<GuildApplicationPendingEvent>(pending =>
            Hud.ConfirmGuildApplication(pending.PendingGuildName)));
        _subscriptions.Add(_connection.Subscribe<FightInvitedEvent>(OpenFightInvite));
        _subscriptions.Add(_connection.Subscribe<BagChangedEvent>(ChangeBag));
        _subscriptions.Add(_connection.Subscribe<BagCapacityChangedEvent>(ChangeBagCapacity));
        _subscriptions.Add(_connection.Subscribe<ShipInfoReceivedEvent>(OpenShipInfo));
        _subscriptions.Add(_connection.Subscribe<ShipBuildStartedEvent>(OpenShipBuild));
        _subscriptions.Add(_connection.Subscribe<ShipBuildChangedEvent>(ChangeShipBuild));
        _subscriptions.Add(_connection.Subscribe<TemporaryBagChangedEvent>(ChangeTemporaryBag));
        _subscriptions.Add(_connection.Subscribe<BagLockReportedEvent>(ChangeBagLock));
        _subscriptions.Add(_connection.Subscribe<ItemActionFailedEvent>(ReportItemActionFailure));
        _subscriptions.Add(_connection.Subscribe<NpcDialogPageShownEvent>(ShowNpcDialogPage));
        _subscriptions.Add(_connection.Subscribe<NpcDialogClosedEvent>(CloseNpcDialogByServer));
        _subscriptions.Add(_connection.Subscribe<NpcShopOpenedEvent>(OpenNpcShop));
        _subscriptions.Add(_connection.Subscribe<BankChangedEvent>(ChangeBank));
        _subscriptions.Add(_connection.Subscribe<DisconnectedEvent>(_ =>
        {
            CloseBankWithoutSend();
            ClearVault();
        }));
        _subscriptions.Add(_connection.Subscribe<ItemRepairStartedEvent>(StartRepair));
        _subscriptions.Add(_connection.Subscribe<ItemRepairRequestedEvent>(asked =>
            Hud.ConfirmRepair(asked.ItemName, asked.Gold)));
        _subscriptions.Add(_connection.Subscribe<DisconnectedEvent>(_ => Hud.EndRepair()));
        _subscriptions.Add(_connection.Subscribe<SeaTradeOpenedEvent>(OpenSeaTrade));
        _subscriptions.Add(_connection.Subscribe<SeaTradeItemChangedEvent>(ChangeSeaTradeItem));
        _subscriptions.Add(_connection.Subscribe<SeaTradeItemsResetEvent>(ResetSeaTradeItems));
        _subscriptions.Add(_connection.Subscribe<BlackMarketOpenedEvent>(OpenBlackMarket));
        _subscriptions.Add(_connection.Subscribe<BlackMarketExchangesChangedEvent>(ChangeBlackMarketExchanges));
        _subscriptions.Add(_connection.Subscribe<BlackMarketExchangedEvent>(ReceiveBlackMarketItems));
        _subscriptions.Add(_connection.Subscribe<BlackMarketExchangeFailedEvent>(ReportBlackMarketFailure));
        _subscriptions.Add(_connection.Subscribe<ForgeOpenedEvent>(OpenBlacksmith));
        _subscriptions.Add(_connection.Subscribe<ForgeCostAskedEvent>(ReceiveForgeCost));
        _subscriptions.Add(_connection.Subscribe<ForgeRejectedEvent>(ReceiveForgeRejection));
        _subscriptions.Add(_connection.Subscribe<ForgeFinishedEvent>(ReceiveForgeResult));
        _subscriptions.Add(_connection.Subscribe<CraftWindowOpenedEvent>(OpenCraft));
        _subscriptions.Add(_connection.Subscribe<CraftRunStartedEvent>(ReceiveCraftRun));
        _subscriptions.Add(_connection.Subscribe<CraftRunRejectedEvent>(ReceiveCraftRejection));
        _subscriptions.Add(_connection.Subscribe<CraftFinishedEvent>(ReceiveCraftResult));
        _subscriptions.Add(_connection.Subscribe<TradeRequestedEvent>(ReceiveTradeRequest));
        _subscriptions.Add(_connection.Subscribe<TradeStartedEvent>(OpenTrade));
        _subscriptions.Add(_connection.Subscribe<TradeCancelledEvent>(CloseTrade));
        _subscriptions.Add(_connection.Subscribe<TradeItemAddedEvent>(added =>
            RefreshTradeIf(_tradeSession.AddItem(added))));
        _subscriptions.Add(_connection.Subscribe<TradeItemRemovedEvent>(removed =>
            RefreshTradeIf(_tradeSession.RemoveItem(removed))));
        _subscriptions.Add(_connection.Subscribe<TradeGoldChangedEvent>(changed =>
            RefreshTradeIf(_tradeSession.ChangeGold(changed))));
        _subscriptions.Add(_connection.Subscribe<TradeLockedEvent>(locked =>
            RefreshTradeIf(_tradeSession.ReceiveLock(locked))));
        _subscriptions.Add(_connection.Subscribe<TradeConfirmedEvent>(confirmed =>
            RefreshTradeIf(_tradeSession.ReceiveConfirm(confirmed))));
        _subscriptions.Add(_connection.Subscribe<TradeFinishedEvent>(FinishTrade));
        _subscriptions.Add(_connection.Subscribe<StallOpenedEvent>(OpenStall));
        _subscriptions.Add(_connection.Subscribe<OfflineModeStartedEvent>(_ => Hud.ShowStallOfflineModeClosing()));
        _subscriptions.Add(_connection.Subscribe<StallClosedEvent>(CloseStallByServer));
        _subscriptions.Add(_connection.Subscribe<StallShownEvent>(ShowStall));
        _subscriptions.Add(_connection.Subscribe<StallItemSoldEvent>(SellStallItem));
        _subscriptions.Add(_connection.Subscribe<StallNameChangedEvent>(changed =>
            _characterRegistry?.Find(changed.CharacterId)?.ChangeStallName(changed.Name)));
        _subscriptions.Add(_connection.Subscribe<DisconnectedEvent>(_ => CloseBlacksmithWithoutCancel()));
        _subscriptions.Add(_connection.Subscribe<DisconnectedEvent>(_ => DiscardCraft()));
        _subscriptions.Add(_connection.Subscribe<QuestPageShownEvent>(ShowQuestPage));
        _subscriptions.Add(_connection.Subscribe<SystemMessageReceivedEvent>(ReceiveSystemMessage));
        _subscriptions.Add(_connection.Subscribe<ScreenNoticeReceivedEvent>(ReceiveScreenNotice));
        _subscriptions.Add(_connection.Subscribe<BroadcastReceivedEvent>(received => Hud.ShowBroadcast(received.Text)));
        _subscriptions.Add(_connection.Subscribe<ScrollTextReceivedEvent>(received =>
            Hud.AddScrollText(received.Text, received.Count)));
        _subscriptions.Add(_connection.Subscribe<PopupNoticeReceivedEvent>(received =>
            Hud.ShowPopupNotice(received.Text)));
        _subscriptions.Add(_connection.Subscribe<LocalMessageReceivedEvent>(AddLocalMessage));
        _subscriptions.Add(_connection.Subscribe<PartyMessageReceivedEvent>(AddPartyMessage));
        _subscriptions.Add(_connection.Subscribe<ChatMessageReceivedEvent>(received =>
            _chat.Add(new ChannelChatMessage(received.Channel, received.SenderName, received.Text))));
        _subscriptions.Add(_connection.Subscribe<PrivateMessageReceivedEvent>(received =>
            _chat.Add(new PrivateChatMessage(received.SenderName, received.TargetName, received.Text))));
        _subscriptions.Add(_connection.Subscribe<QuestLogListedEvent>(ListQuests));
        _subscriptions.Add(_connection.Subscribe<QuestLogAddedEvent>(AddQuest));
        _subscriptions.Add(_connection.Subscribe<QuestLogStateChangedEvent>(ChangeQuestState));
        _subscriptions.Add(_connection.Subscribe<QuestLogRemovedEvent>(RemoveQuest));
        _subscriptions.Add(_connection.Subscribe<QuestDetailsShownEvent>(ShowQuestDetails));
        _subscriptions.Add(_connection.Subscribe<QuestProgressChangedEvent>(ChangeQuestProgress));
        _subscriptions.Add(_connection.Subscribe<NpcQuestMarkChangedEvent>(ChangeQuestMark));

        _floatingOrigin = new FloatingOrigin(WorldRoot);

        EffectRenderer = new EffectRenderer();
        EffectRenderer.Setup(_content.TextureCache, _content.ModelFactory, _content.EffectLibrary,
            _content.TableReader);
        WorldRoot.AddChild(EffectRenderer);
        PlayerController.MoveTargetMarker.Setup(_content.ModelFactory);
        PlayerController.ClickRing.Setup(_content.TextureCache);
        PlayerController.AttackSign.Setup(_content.ModelFactory);

        GameMenu.SettingsRequested += OpenSettingsWindow;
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
        Hud.SkillUpgradeRequested += skillId => _connection.Send(new UpgradeSkillCommand(skillId));
        Hud.StatPointSpendRequested += stat => _connection.Send(new SpendStatPointCommand(stat));
        Hud.LootFilterChanged += ChangeLootFilter;
        Hud.SkillUseRequested += UseSkill;
        Hud.NpcDialogCloseRequested += CloseNpcDialog;
        Hud.NpcDialogOptionSelected += index => RunNpcDialogStep(_npcDialog.SelectOption(index));
        Hud.NpcDialogFocusMoveRequested += MoveNpcDialogFocus;
        Hud.NpcDialogFocusedRowSelectRequested += () => RunNpcDialogStep(_npcDialog.SelectFocusedRow());
        Hud.NpcDialogLinkClicked += partIndex =>
            RunNpcDialogStep(_npcDialog.FollowLink(partIndex, Map.Entry.DisplayName, FindAreaIdAt, _linkPlaces));
        Hud.NpcDialogObjectiveLinkClicked += (objectiveIndex, partIndex) =>
            RunNpcDialogStep(_npcDialog.FollowObjectiveLink(objectiveIndex, partIndex, Map.Entry.DisplayName,
                FindAreaIdAt, _linkPlaces));
        Hud.NpcDialogQuestSelected += index => RunNpcDialogStep(_npcDialog.SelectQuest(index));
        Hud.NpcDialogRewardSelected += SelectQuestReward;
        Hud.NpcDialogBackRequested += BackFromQuestPage;
        Hud.NpcDialogQuestPageConfirmed += () => RunNpcDialogStep(_npcDialog.ConfirmQuestPage());
        Hud.QuestSelected += SelectQuest;
        Hud.QuestAbandonConfirmed += questId => _connection.Send(new AbandonQuestCommand(questId));
        Hud.QuestPinToggled += ToggleQuestPin;
        Hud.QuestAutoPinToggled += ChangeQuestAutoPin;
        Hud.QuestLinkClicked += partIndex => FollowQuestLink(_questLog.FollowLink(partIndex));
        Hud.QuestObjectiveLinkClicked += (questId, objectiveIndex, partIndex) =>
            FollowQuestLink(_questLog.FollowObjectiveLink(questId, objectiveIndex, partIndex));
        Hud.TownRespawnRequested += ReturnToTown;
        Hud.ReviveOfferAnswered += AnswerReviveOffer;
        Hud.DockShipSelected += SelectDockShip;
        Hud.DockListCancelled += ReopenNpcDialogPage;
        Hud.NpcShopBuyRequested += BuyShopItem;
        Hud.BankCloseRequested += CloseBank;
        Hud.BankDepositRequested += DepositBankItem;
        Hud.BankWithdrawalRequested += WithdrawBankItem;
        Hud.BankRearrangeRequested += RearrangeBankItem;
        Hud.NpcShopSellRequested += SellBagItem;
        Hud.ItemRepairRequested += RepairItem;
        Hud.ItemRepairAnswered += isAccepted => _connection.Send(new AnswerItemRepairCommand(isAccepted));
        Hud.SeaTradeBuyRequested += BuySeaTradeItem;
        Hud.SeaTradeSellRequested += SellCargoItem;
        Hud.BlackMarketExchangeRequested += ExchangeBlackMarketItems;
        Hud.BlacksmithCloseRequested += CloseBlacksmith;
        Hud.BlacksmithSlotDropped += PutBlacksmithItem;
        Hud.BlacksmithSlotTakeRequested += TakeBlacksmithItem;
        Hud.BlacksmithBagItemPutRequested += PutBlacksmithItemInFreeSlot;
        Hud.BlacksmithActionRequested += SubmitBlacksmith;
        Hud.BlacksmithCombineConfirmed += () => SendBlacksmithCommands(_blacksmith.ConfirmCombine());
        Hud.BlacksmithCombineCancelled += CancelBlacksmithCombine;
        Hud.BlacksmithCostAnswered += AnswerBlacksmithCost;
        Hud.CraftCloseRequested += CloseCraft;
        Hud.CraftSlotDropped += PutCraftItem;
        Hud.CraftSlotTakeRequested += TakeCraftItem;
        Hud.CraftBagItemPutRequested += PutCraftItemInFreeSlot;
        Hud.CraftStartRequested += StartCraft;
        Hud.CraftStopRequested += () => SendCraftCommands(_craft.Stop());
        Hud.CraftBetRequested += isBig => SendCraftCommands(_craft.Bet(isBig));
        Hud.CraftRunAdded += () => RefreshCraftWhen(_craft.AddRun());
        Hud.CraftRunRemoved += () => RefreshCraftWhen(_craft.RemoveRun());
        Hud.ShipInfoRequested += RequestShipInfo;
        Hud.CargoItemMoveRequested += MoveCargoItem;
        Hud.CargoItemSplitRequested += SplitCargoItem;
        Hud.CargoItemThrowRequested += ThrowCargoItem;
        Hud.ShipBuildPartStepRequested += StepShipBuildPart;
        Hud.ShipBuildRequested += BuildShip;
        Hud.ShipBuildCancelled += CancelShipBuild;
        Hud.MapClicked += WalkToMapPoint;
        Hud.MonsterInfoRequested += monsterId => OpenMonsterInfo(_characterTable[monsterId]);
        Hud.FightRequested += AskToFight;
        Hud.FightInviteAnswered += isAccepted => _connection.Send(new FightAnswerCommand(isAccepted));
        Hud.PartyInviteRequested += InviteToParty;
        Hud.TradeRequested += RequestTrade;
        Hud.TradeCancelRequested += CancelTrade;
        Hud.TradeItemPutRequested += (tradeSlot, bagSlot, count) =>
            SendTradeCommand(_tradeSession.Put(tradeSlot, bagSlot, count));
        Hud.TradeItemTakeRequested += tradeSlot => SendTradeCommand(_tradeSession.Take(tradeSlot));
        Hud.TradeGoldSetRequested += gold => SendTradeCommand(_tradeSession.SetGold(gold));
        Hud.TradeLockRequested += () => SendTradeCommand(_tradeSession.Lock());
        Hud.TradeConfirmRequested += () => SendTradeCommand(_tradeSession.Confirm());
        Hud.StallSetUpRequested += SetUpStall;
        Hud.StallOfflineModeRequested += StartStallOfflineMode;
        Hud.StallItemPutRequested += PutStallItem;
        Hud.StallItemTakeRequested += slot => RefreshStallSetupIf(_stallSetup.Take(slot));
        Hud.StallCloseRequested += CloseStall;
        Hud.StallViewCloseRequested += CloseStallView;
        Hud.StallBuyRequested += BuyStallItem;
        Hud.StallViewRequested += RequestStallView;
        Hud.PartyLeaveRequested += () => _connection.Send(new LeavePartyCommand());
        Hud.PartyKickRequested += memberId => _connection.Send(new KickPartyMemberCommand(memberId));
        Hud.OwnMenuRequested += OpenOwnMenu;
        Hud.PartyMemberMenuRequested += OpenPartyMemberMenu;
        Hud.PartyMemberFollowRequested += FollowPartyMember;
        Hud.PlayerFrameClicked += CastArmedSkillOnPlayer;
        Hud.PartyFrameClicked += CastArmedSkillOnPartyMember;
        Hud.FollowRequested += StartFollow;
        Hud.ChatNameMenuRequested += OpenNameMenu;
        Hud.GuildMemberMenuRequested += OpenNameMenu;
        Hud.GuildCreateRequested += (guildName, password) =>
            _connection.Send(new CreateGuildCommand(guildName, password));
        Hud.GuildCreateCancelled += () => _connection.Send(new CancelGuildCreateCommand());
        Hud.GuildApplyRequested += guildId => _connection.Send(new ApplyToGuildCommand(guildId));
        Hud.GuildApplicationConfirmed += () => _connection.Send(new ConfirmGuildApplicationCommand());
        Hud.GuildApplicationCancelled += () => _connection.Send(new CancelGuildApplicationCommand());
        Hud.GuildApproveRequested += characterId =>
            SendAndListGuildApplicants(new ApproveGuildApplicantCommand(characterId));
        Hud.GuildRejectRequested += characterId =>
            SendAndListGuildApplicants(new RejectGuildApplicantCommand(characterId));
        Hud.GuildKickRequested += characterId => _connection.Send(new KickGuildMemberCommand(characterId));
        Hud.GuildPermissionChangeRequested += (characterId, permission) =>
            _connection.Send(new ChangeGuildPermissionCommand(characterId, permission));
        Hud.GuildMottoChangeRequested += motto => _connection.Send(new ChangeGuildMottoCommand(motto));
        Hud.GuildLeaveRequested += () => _connection.Send(new LeaveGuildCommand());
        Hud.GuildDisbandRequested += password => _connection.Send(new DisbandGuildCommand(password));
        Hud.GuildWarBidRequested += BidForGuildWarRank;
        Hud.VaultRequested += RequestVault;
        Hud.VaultLogRequested += OpenVaultLog;
        Hud.VaultLogPreviousPageRequested += GoToPreviousVaultLogPage;
        Hud.VaultLogNextPageRequested += GoToNextVaultLogPage;
        Hud.VaultDepositRequested += DepositVaultItem;
        Hud.VaultWithdrawalRequested += WithdrawVaultItem;
        Hud.VaultRearrangeRequested += RearrangeVaultItem;
        Hud.VaultGoldDepositRequested += DepositVaultGold;
        Hud.VaultGoldWithdrawalRequested += WithdrawVaultGold;
        Hud.ChatSendRequested += SendChat;
        Hud.ChatPrivateMessageSendRequested += (targetName, text) =>
            _connection.Send(new SendPrivateMessageCommand(targetName, text));
        Hud.WindowToggleRequested += ToggleWindow;
        Hud.GameMenuRequested += OpenGameMenu;

        PlayerDied += ShowDeathPrompt;
        _systemFeed.Announced += Hud.ShowScreenText;

        PlayerController.NpcClicked += ClickNpc;
        PlayerController.SceneEventClicked += ClickSceneEvent;
        PlayerController.GroundClicked += ClickGround;
        PlayerController.TargetClicked += ClickTarget;
        PlayerAttack.CastFailed += _systemFeed.Write;
        PlayerAttack.ArmedSkill.Changed += () => Hud.ChangeChatClickThrough(PlayerAttack.ArmedSkill.Skill != null);
        PlayerController.MonsterInfoRequested += monster => OpenMonsterInfo(monster.Entry);
        PlayerController.PlayerMenuRequested += OpenPlayerMenu;
        PlayerController.PostureObjectClicked += ClickPostureObject;
        PlayerController.RestClicked += TurnInRest;
        PlayerController.GroundItemClicked += ClickGroundItem;
        PlayerController.StallSignClicked += RequestStallView;
        PlayerController.FollowRequested += StartFollow;
        PlayerController.FollowCancelRequested += CancelFollow;
        PlayerAttack.SitCast += EndFollow;
        PlayerAttack.StallSetupAction = OpenStallSetup;

        GroundItemCollector.WalkRequested += WalkToGroundItem;
        GroundItemCollector.PickUpRequested += PickUpGroundItem;
        GroundItemCollector.AutoPickTimer.Timeout += PickUpAllGroundItems;

        LoadingScreen.VisibilityChanged += UpdateHudVisibility;
        LoadingScreen.FadedOut += ShowZoneBanner;

        Map.Setup(_content, EffectRenderer);

        _connection.Send(new SyncTemporaryBagCommand());
        _connection.Send(new SyncQuestLogCommand());

        EnterMap();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (LoadingScreen.Visible || GameMenu.IsLocked || !IsStandingInWorld()
            || (GetViewport().HasTextFieldFocus() && !inputEvent.IsActionPressed(InputActionName.Cancel)))
        {
            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();

            if (PlayerAttack.ArmedSkill.Skill != null)
            {
                PlayerAttack.ArmedSkill.Cancel();
            }
            else
            {
                StepBack();
            }
        }
        else if (Hud.FindWindowAction(inputEvent) is { } windowAction)
        {
            GetViewport().SetInputAsHandled();

            ToggleWindow(windowAction);
        }
        else if (inputEvent.IsActionPressed(HudScreen.GuildWindowAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            ToggleGuildWindow();
        }
        else if (inputEvent.IsActionPressed(SettingsWindowAction, exactMatch: true) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            SettingsWindow.Toggle();
        }
        else if (inputEvent.IsActionPressed(RestAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            ToggleRest();
        }
        else if (inputEvent.IsActionPressed(AutoPickAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            ToggleAutoPick();
        }
        else if (inputEvent.IsActionPressed(PickUpAllAction) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            PickUpAllGroundItems();
        }
        else if (inputEvent.IsActionPressed(StallSignsAction, exactMatch: true) && !GameMenu.IsOpen)
        {
            GetViewport().SetInputAsHandled();

            ToggleStallSigns();
        }
        else if (!GameMenu.IsOpen)
        {
            UseHotbarKey(inputEvent);
        }
    }

    private void ToggleWindow(StringName action)
    {
        if (!CanToggleWindow())
        {
            return;
        }

        if (action == HudScreen.GuildWindowAction)
        {
            ToggleGuildWindow();
        }
        else
        {
            Hud.ToggleWindow(action);
        }
    }

    private bool CanToggleWindow()
    {
        return !LoadingScreen.Visible && !GameMenu.IsLocked && !GameMenu.IsOpen && IsStandingInWorld();
    }

    private void OpenGameMenu()
    {
        if (LoadingScreen.Visible || !IsStandingInWorld())
        {
            return;
        }

        GameMenu.Open();
        UpdateInputGate();
    }

    private void OpenSettingsWindow()
    {
        UpdateInputGate();
        SettingsWindow.Show();
    }

    private void UseHotbarKey(InputEvent inputEvent)
    {
        var slot = HotbarKeys.FindSlot(inputEvent, _hotbar);

        if (slot != null)
        {
            GetViewport().SetInputAsHandled();

            _hotbar.Use(slot.Value);
        }
        else if (HotbarKeys.IsPageTurn(inputEvent))
        {
            GetViewport().SetInputAsHandled();

            _hotbar.TurnPage();
        }
    }

    public override void _Process(double delta)
    {
        if (IsStandingInWorld())
        {
            var mainCharacter = _predictedMotion.Character;

            _predictedMotion.Process(delta);
            ShowHits();
            ApplyQueuedStateLists();
            ShowPickedCharacters();
            GroundItems.ShowNames(PlayerController.HoveredGroundItem,
                _inputGate.IsActionPressed(InputActionName.ShowAllNames) && !GetViewport().HasTextFieldFocus());
            GroundItemCollector.Update(_predictedMotion);
            UpdateNavigator(mainCharacter.Motion.MapPosition, delta);
            UpdateFollow(mainCharacter.Motion, delta);
            _floatingOrigin.Recentre(mainCharacter.Position);
            _zoneWatcher?.CheckZoneAt(mainCharacter.Motion.MapPosition);

            Hud.UpdateMapPlayer(new MapPlayer(mainCharacter.Motion.MapPosition, mainCharacter.Motion.Yaw,
                    mainCharacter.State.TeamLeaderId, mainCharacter.State.Side, _player.State.Level),
                FindMapCharacters(mainCharacter),
                _navigator.Target ?? (_followController.TargetId == null ? _predictedMotion.WalkTarget : null),
                FindCameraYaw());

            CloseNpcDialogByDistance();
            CloseNpcShopByDistance();
            CloseSeaTradeByDistance();
            CloseBlackMarketByDistance();
            CloseBlacksmithByDistance();
            CloseCraftByDistance();
            RemoveExpiredTradeRequests();
            TickForging(TimeSpan.FromSeconds(delta));
            TickCraftRun(TimeSpan.FromSeconds(delta));
            CloseNpcDialogByTimeout(TimeSpan.FromSeconds(delta));
            RunNpcDialogRequestStep(_npcDialogRequest.Update(ToContractPoint(mainCharacter.Motion.MapPosition),
                mainCharacter.Motion.IsMoving, FindNpcPosition));
            RunSceneEventRequestStep(_sceneEventRequest.Update(ToContractPoint(mainCharacter.Motion.MapPosition),
                _predictedMotion.IsMoving, FindSceneEvent));
            RunTradeRequestStep(_tradeRequest.Update(ToContractPoint(mainCharacter.Motion.MapPosition),
                _predictedMotion.IsMoving, FindPlayerPosition));
            RunStallRequestStep(_stallRequest.Update(ToContractPoint(mainCharacter.Motion.MapPosition),
                mainCharacter.Motion.IsMoving, FindSellerPosition));
            RunMainCharacterPoseStep(_mainCharacterPose.Update(ToContractPoint(mainCharacter.Motion.MapPosition),
                _predictedMotion.IsMoving));

            Map.SetStreamingCenter(mainCharacter.Position);
            FadeSceneObjects(mainCharacter.GlobalPosition, delta);
            EffectRenderer.Manager.ShowCentre = EffectRenderer.ToLocal(mainCharacter.GlobalPosition);
        }
    }

    public override void _ExitTree()
    {
        _settings.MountsShownChanged -= ChangeMountsShown;
        _settings.ShadowQualityChanged -= ChangeShadows;
        _cancellationTokenSource.Cancel();
        _cancellationTokenSource.Dispose();
        _bossWatch?.Dispose();
        _bossWatch = null;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationPredelete)
        {
            ReleaseSubscriptions();
        }
    }

    private void FadeSceneObjects(Vector3 mainCharacterPosition, double delta)
    {
        foreach (var fading in Map.SceneObjects.FadingObjects)
        {
            fading.Update(mainCharacterPosition, delta);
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

            ShowLoadingScreen(!isSameMap && entered.EnterType == EnterType.Carry);
            ResetWorldState();

            if (isSameMap)
            {
                PlacePlayer(entered);
            }
            else
            {
                _tradeSession.Leave();
                Hud.CloseTrade();
                LeaveStall();
                RefreshInvites();
                ShowTip();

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

        _systemFeed.Announce(new LocalizedText(ServerErrorText.ToKey(failed.Code)));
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

        CloseBankWithoutSend();
        CloseBlacksmith();
        CloseCraftByTrigger();
        Hud.CloseWindows();
        Hud.CloseFightInvite();
        Hud.HideZoneBanner();
        Hud.ClearScrollLine();
        GameMenu.Dismiss();

        _deathPrompt.Respawn();
        Hud.ShowDeathPrompt(_deathPrompt);

        PlayerController.Release();
        PlayerAttack.Release();
        _bossWatch?.Dispose();
        _bossWatch = null;
        Camera.Unfollow();

        _predictedMotion = null;
        _navigator = null;
        _followController = null;
        _walkability = null;
        _player = null;
        _ship = null;
        _mainCharacterSwitch = null;
        _askedFightKind = null;

        UpdateHudVisibility();

        _stateListQueue.Clear();
        _areaStateLook.StopAll();
        _questProgressAnnouncer.Clear();
        _characterRegistry.RemoveAll();
        _sceneEventRegistry.RemoveAll();
        GroundItemCollector.Cancel();
        GroundItems.DespawnAll();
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
        _nameFilterTable = await tableReader.ReadNameFilter(cancellationToken);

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
        _skillTable = await tableReader.ReadSkills(cancellationToken);
        _skillStateTable = await tableReader.ReadSkillStates(cancellationToken);
        _areaStateLook = AreaStateLook.Create(EffectRenderer, Map, _skillStateTable);
        AddChild(_areaStateLook);
        var questTable = await tableReader.ReadQuests(cancellationToken);
        _npcTable = await tableReader.ReadNpcs(cancellationToken);
        _spawnAreaTable = await tableReader.ReadSpawnAreas(cancellationToken);
        _monsterListTable = await tableReader.ReadMonsterList(cancellationToken);
        _linkPlaces = new LinkPlaceLookup(await tableReader.ReadMaps(cancellationToken), _npcTable, _areaTable);
        _questProgressAnnouncer = new QuestProgressAnnouncer(_itemTable, _characterTable);

        var jobTable = await tableReader.ReadJobs(cancellationToken);
        var itemTooltipMapper = new ItemTooltipMapper(_itemTable, await tableReader.ReadItemTypes(cancellationToken),
            await tableReader.ReadItemPrefixes(cancellationToken),
            _gemTable, await tableReader.ReadFairySkills(cancellationToken), jobTable, _characterTable);

        _hotbar = new Hotbar(_skillTable, _skillBag, PlayerAttack.ArmedSkill, PlayerAttack.UseSkill,
            _itemTable, _inventory, UseHotbarItem, _connection.Send);

        var emoticons = await EmoticonSet.Load(_content.TextureCache);

        Hud.Setup(jobTable, _itemTable, _gemTable, itemTooltipMapper, _content.TextureCache, _characterTable,
            _content.ModelFactory, _rigTable, questTable, _shipTable, _shipPartTable, _skillTable, _skillBag,
            _hotbar, _localizer, _settings, _worldCursorService, _chat, _systemFeed, emoticons, _blockList,
            _refineEffectTable, _content.EffectLibrary, tableReader);
        SpeechBubbles.Setup(emoticons);
    }

    private async Task LoadMap(MapEnteredEvent entered, CancellationToken cancellationToken)
    {
        var shaderWarmUp = EffectRenderer.WarmShaders(cancellationToken);

        await Map.Load(lookup => lookup.FindByName(entered.MapName),
            LoadingScreen.Visible ? LoadingScreen.SetStage : null,
            (mapEntry, mapGrid) => ShowDestination(mapEntry, mapGrid, entered), cancellationToken);

        var mapGrid = Map.Grid;
        var zoneLookup = CreateDestinationLookup(Map.Entry, mapGrid);

        var spawnPoint = ToSpawnPoint(entered);

        _destination = zoneLookup.FindAt(spawnPoint);

        _zoneWatcher = new ZoneWatcher(Map.Entry, mapGrid, zoneLookup);
        _zoneWatcher.AreaAnnounced += ShowAnnouncedZone;
        _zoneWatcher.AreaEntered += PlayAreaMusic;
        _zoneWatcher.RuleChanged += WriteFightZoneChange;
        WriteFightZoneChange(mapGrid.ZoneRuleAt((int)Math.Floor(spawnPoint.X), (int)Math.Floor(spawnPoint.Y)));

        var source = _content.ContentRoot.Source;
        var mapEntry = Map.Entry;
        var mapSize = new Vector2I(mapGrid.TileCountX, mapGrid.TileCountY);
        var images = await Task.Run(() => MapImages.Open(source, mapEntry, mapSize), cancellationToken);

        Hud.ChangeMap(images, source, mapSize, zoneLookup, mapEntry.DisplayName ?? mapEntry.Name);
        Hud.SetMapPlaces(MapAreaLabel.List(mapGrid, _areaTable),
            _npcTable.Where(npc => npc.MapName == mapEntry.DisplayName).ToList(),
            MapSpawnArea.List(_spawnAreaTable, _characterTable, mapEntry.Name));
        Hud.SetNpcListPlaces(mapEntry.DisplayName ?? mapEntry.Name, MapListRow.ListNpcs(_npcTable, mapEntry.DisplayName),
            MapListRow.ListMonsters(_monsterListTable, mapEntry.DisplayName, _characterTable));

        Nameplates.Setup(Camera, _inputGate, _localizer);

        _positionalSound = new PositionalSound(_audio, Camera, WorldRoot);
        _characterRegistry = new CharacterRegistry(Characters, Nameplates, _characterTable, _content.ModelFactory,
            _content.TextureCache, _rigTable, _itemTable, _refineEffectTable, _gemTable, _shipTable, _shipPartTable, Map.Grid,
            EffectRenderer, _hitQueue, _skillStateTable, _positionalSound);
        _characterRegistry.CharacterAdded += character =>
            character.SkillStates.Changed += _ => FollowSkillStates(character);
        _characterRegistry.ChangeMountsShown(_settings.AreMountsShown);
        _characterRegistry.ChangeShadowCast(_settings.ShadowQuality != ShadowQuality.Off);
        _sceneEventRegistry = new SceneEventRegistry(SceneEvents, SceneEventMarkerScene, Map.Grid, EffectRenderer,
            _content.ModelFactory);
        GroundItems.Setup(_itemTable, _content.ModelFactory, EffectRenderer, Map.Grid, _localizer,
            _settings.FilteredItemIds);

        var player = PlacePlayer(entered);
        var sceneObjectWait = LoadingScreen.Visible
            ? Map.WaitForSceneObjects(LoadingScreen.SetStage, LoadingScreen.SetStageFraction, cancellationToken)
            : Task.CompletedTask;

        await WaitForBody(player, cancellationToken);
        await sceneObjectWait;
        await shaderWarmUp;

        LoadingScreen.Finish();
    }

    private void ShowDestination(MapEntry mapEntry, MapGrid mapGrid, MapEnteredEvent entered)
    {
        LoadingScreen.ShowDestination(CreateDestinationLookup(mapEntry, mapGrid).FindAt(ToSpawnPoint(entered)));
    }

    private DestinationLookup CreateDestinationLookup(MapEntry mapEntry, MapGrid mapGrid)
    {
        return new DestinationLookup(mapEntry, _areaTable, mapGrid, mapName => _localizer.Text(SeaRegionKey,
            new Dictionary<string, object> { ["map"] = mapName }));
    }

    private static Vector2 ToSpawnPoint(MapEnteredEvent entered)
    {
        var position = entered.Ships.FirstOrDefault(ship => ship.WorldId == entered.MainCharacterId)?.Position
                       ?? entered.Character.Position;

        return new Vector2(position.X, position.Y);
    }

    private void WriteFightZoneChange(ZoneRule rule)
    {
        var isInFightZone = rule != ZoneRule.Safe;

        if (isInFightZone == _isInFightZone)
        {
            return;
        }

        _isInFightZone = isInFightZone;
        _systemFeed.Write(new LocalizedText(isInFightZone ? "world.zone-entered.battle" : "world.zone-entered.safe"));
    }

    private void PlayAreaMusic(byte areaId)
    {
        if (Map.Entry.ShowsAreaNames && _areaTable.TryGetById(areaId, out var area))
        {
            _audio.PlayMusic(area.MusicPath);
        }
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
        _shipCargo.Load(entered);
        _ownShips = entered.Ships;
        _canParty = entered.CanParty;
        _skillBag.Change(entered.SkillBag);
        _hotbar.Load(entered.Character.WorldId, entered.HotbarSlots);

        var player = _characterRegistry.Add(entered.Character, entered.Character);

        _player = player;
        _ship = PlaceLaunchedShip(entered);

        _chat.ChangeGuild(entered.Character.GuildId != 0);

        var mainCharacter = _ship ?? player;

        _mainCharacterSwitch = new MainCharacterSwitch(mainCharacter.State.WorldId);

        Map.SetStreamingCenter(mainCharacter.Position);
        BindMainCharacter(mainCharacter);
        Map.CreateMeshesInView(Camera);
        QueueStateList(player.State.WorldId, entered.SkillStates, SkillStateListType.Full);

        foreach (var (shipId, states) in entered.ShipSkillStates)
        {
            QueueStateList(shipId, states, SkillStateListType.Full);
        }

        Hud.SetPlayer(player.State);
        Hud.SetShip(_ship?.State);
        RefreshInventory();
        RefreshQuestLog();

        UpdateHudVisibility();
        UpdateInputGate();

        Log.Info($"entered {Map.Entry.DisplayName} ({Map.Entry.Name}) at ({mainCharacter.State.Position.X} m, "
                 + $"{mainCharacter.State.Position.Y} m) facing {mainCharacter.State.Angle} as "
                 + $"{mainCharacter.State.Name}, standing at {mainCharacter.Position}, own ships {_ownShips.Count}");

        return mainCharacter;
    }

    private Character? PlaceLaunchedShip(MapEnteredEvent entered)
    {
        if (entered.MainCharacterId == entered.Character.WorldId)
        {
            return null;
        }

        if (_ownShips.FirstOrDefault(ownShip => ownShip.WorldId == entered.MainCharacterId) is not { } ship)
        {
            Log.Warning($"main character {entered.MainCharacterId} is not the player and not an own ship, "
                        + $"the player {entered.Character.Name} is the main character");

            return null;
        }

        _characterRegistry.Detach(entered.Character.WorldId);

        return _characterRegistry.Add(ship, entered.Character);
    }

    private void BindMainCharacter(Character mainCharacter)
    {
        var preMoveTime = _predictedMotion?.PreMoveTime;
        var walkability = new Walkability(Map.Grid, mainCharacter.State.ControlType,
            mainCharacter.Entry.Movement.Terrain);

        var pathfinder = new Pathfinder(walkability);

        GroundItemCollector.Cancel();

        _predictedMotion = new PredictedMotion(mainCharacter, _connection, pathfinder);
        _navigator = new Navigator(Map.Grid, mainCharacter.Entry.Movement.Terrain, pathfinder);
        _followController = new FollowController(pathfinder, mainCharacter.IsShip);
        _walkability = walkability;
        _mainCharacterPose = new MainCharacterPose(mainCharacter.State.WorldId, TimeProvider.System);

        if (preMoveTime is { } seconds)
        {
            _predictedMotion.PreMoveTime = seconds;
        }

        Camera.Follow(mainCharacter.CameraTarget, _inputGate, _worldCursorService);
        Nameplates.ChangeMainCharacter(mainCharacter);
        Hud.SetMainCharacterStates(mainCharacter.SkillStates);

        var characterPicker = new CharacterPicker(_characterRegistry, mainCharacter.State.WorldId);

        _stateRestrictions = new StateRestrictions(mainCharacter.SkillStates);
        _canMainCharacterWalk = _stateRestrictions.CanWalk;

        _castCheck = new CastCheck(_skillBag, _inventory.Equipment,
            _itemTable.Select(CharacterInventory.FindSkillId).OfType<int>().ToHashSet(), _stateRestrictions,
            () => _player!.State, skill => _skillBag.CooldownClock.Check(skill, DateTime.UtcNow));
        PlayerAttack.Setup(_connection, _predictedMotion, _skillTable, _skillBag, _castCheck);
        _bossWatch?.Dispose();
        _bossWatch = new BossWatch(_characterRegistry, PlayerAttack, mainCharacter, Hud.SetBoss);
        FollowRing.Setup(Map.Grid);
        PlayerController.Setup(Camera, WorldRoot, Map.Grid, _predictedMotion, _inputGate, characterPicker,
            new SceneEventPicker(_sceneEventRegistry, _ship != null),
            new PostureObjectPicker(Map.SceneObjects, characterPicker), _mainCharacterPose, _worldCursorService,
            _stateRestrictions);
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

        if (!IsStandingInWorld())
        {
            return;
        }

        if (appeared.SeeType == SeeType.Switch)
        {
            AddSwitchedCharacter(appeared.Character);
            QueueStateList(worldId, appeared.SkillStates, SkillStateListType.Full);

            return;
        }

        if (IsOwnCharacter(worldId) || IsMainCharacter(worldId))
        {
            return;
        }

        _characterRegistry.Remove(worldId);
        _sceneEventRegistry.Remove(worldId);
        _characterRegistry.Add(appeared.Character, _player.State);
        QueueStateList(worldId, appeared.SkillStates, SkillStateListType.Full);

        AddCharacterSceneEvent(appeared);
    }

    private void AddSwitchedCharacter(CharacterState seen)
    {
        var character = seen.ShipLook != null ? seen with { LifeState = CharacterLifeState.Idle } : seen;

        if (_characterRegistry.Find(character.WorldId) is not { } kept)
        {
            _characterRegistry.Add(character, _player!.State);
        }
        else if (!kept.IsInsideTree())
        {
            _characterRegistry.Reattach(character);

            if (character.ShipLook is { } shipLook)
            {
                kept.Revive();
                kept.ChangeShipLook(shipLook);
            }

            if (kept == _player)
            {
                _characterRegistry.ChangePlayer(kept.State);
                _chat.ChangeGuild(kept.State.GuildId != 0);
                Hud.SetPlayer(kept.State);
            }
        }

        RunMainCharacterSwitchStep(_mainCharacterSwitch!.Appear(character.WorldId));
    }

    private void AddCharacterSceneEvent(CharacterAppearedEvent appeared)
    {
        if (appeared.SceneEvent is not { } sceneEvent)
        {
            return;
        }

        if (!_sceneEventTable.TryGetById(sceneEvent.Id, out var entry))
        {
            Log.Warning($"character {appeared.Character.WorldId} has scene event {sceneEvent.Id}, which the scene "
                        + "event table does not have, ignored");

            return;
        }

        _sceneEventRegistry.Add(new SceneEventSpot(appeared.Character.WorldId, 0, appeared.Character.Position, entry),
            sceneEvent.Name);
    }

    private void RemoveCharacter(CharacterDisappearedEvent disappeared)
    {
        var worldId = disappeared.WorldId;

        if (!IsStandingInWorld())
        {
            return;
        }

        if (Hud.PlayerMenuTargetId == worldId)
        {
            Hud.ClosePlayerMenu();
        }

        ReleaseQuestProgress(worldId);

        if (_stallView.IsOpen && _stallView.SellerId == worldId)
        {
            CloseStallView();
        }

        if (disappeared.SeeType == SeeType.Switch)
        {
            RunMainCharacterSwitchStep(_mainCharacterSwitch!.Disappear(worldId));
        }
        else if (!IsOwnCharacter(worldId) && !IsMainCharacter(worldId))
        {
            _characterRegistry.Remove(worldId);
            _sceneEventRegistry.Remove(worldId);
        }
    }

    private void ChangeMainCharacter(MainCharacterChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var isInWorld = _characterRegistry.Find(changed.MainCharacterId) is { } character && character.IsInsideTree();

        Log.Info($"main character change to {changed.MainCharacterId} from {changed.WorldId}, in the world: "
                 + $"{isInWorld}");

        RunMainCharacterSwitchStep(_mainCharacterSwitch!.Request(changed.MainCharacterId, isInWorld));
    }

    private void RunMainCharacterSwitchStep(MainCharacterSwitchStep step)
    {
        if (step.BindId is { } bindId && _characterRegistry.Find(bindId) is { } mainCharacter)
        {
            SwitchMainCharacter(mainCharacter);
        }

        if (step.DetachId is { } detachId)
        {
            _characterRegistry.Detach(detachId);
        }
    }

    private void SwitchMainCharacter(Character mainCharacter)
    {
        _ship = mainCharacter == _player ? null : mainCharacter;

        CancelWalkRequests();
        CloseNpcDialog();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        Hud.CloseWindows();
        Hud.SetShip(_ship?.State);
        BindMainCharacter(mainCharacter);

        Log.Info($"main character is {mainCharacter.State.Name} ({mainCharacter.State.WorldId}) at "
                 + $"{mainCharacter.Motion.MapPosition}, on a ship: {_ship != null}");
    }

    private void ShowDockList(DockListShownEvent shown)
    {
        // TODO: Show the bag list.
        if (shown.ListType is DockListType.Bag)
        {
            Log.Info($"dock list {shown.ListType} of NPC {shown.NpcId} with {shown.Ships.Count} ships ignored");

            return;
        }

        if (!IsStandingInWorld())
        {
            return;
        }

        CloseNpcDialog();
        CloseBank();
        Hud.ShowLaunchList(shown.NpcId, shown.ListType, LaunchListEntry.Match(shown.Ships, _ownShips));
    }

    private void RequestShipInfo()
    {
        if (_ship != null && IsStandingInWorld())
        {
            _connection.Send(new RequestShipInfoCommand());
        }
    }

    private void OpenShipInfo(ShipInfoReceivedEvent received)
    {
        if (_ship == null || !IsStandingInWorld())
        {
            return;
        }

        if (received.Info.ShipId != _ship.State.WorldId)
        {
            Log.Warning($"the ship info is for ship {received.Info.ShipId} and the main character is "
                        + $"{_ship.State.WorldId}");

            return;
        }

        Hud.OpenShipInfo(received.Info, _ship.State, MainShipCargo);
    }

    private ShipCargo MainShipCargo => _shipCargo.FindOrAdd(_ship!.State.WorldId);

    private bool IsOwnShip(uint worldId)
    {
        return _ship?.State.WorldId == worldId || _ownShips.Any(ship => ship.WorldId == worldId);
    }

    private void MoveCargoItem(int source, int destination)
    {
        if (_ship != null && IsStandingInWorld() && MainShipCargo.MoveItem(source, destination) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SplitCargoItem(int source, int count, int destination)
    {
        if (_ship != null && IsStandingInWorld() && MainShipCargo.SplitItem(source, count, destination) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void ThrowCargoItem(int source, int count)
    {
        if (_ship == null || !IsStandingInWorld())
        {
            return;
        }

        var dropPosition = ToContractPoint(_predictedMotion.Character.Motion.MapPosition);

        if (MainShipCargo.ThrowItem(source, count, dropPosition, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void OpenShipBuild(ShipBuildStartedEvent started)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        _shipBuild = ShipBuildDraft.Start(started.Build, _shipTable);

        if (_shipBuild.Ship == null)
        {
            Log.Warning($"the ship table has no ship {started.Build.ShipTypeName}, the ship builder shows no ship");
        }

        CloseNpcDialog();
        CloseBank();
        Hud.OpenShipBuild(_shipBuild);
    }

    private void ChangeShipBuild(ShipBuildChangedEvent changed)
    {
        if (_shipBuild == null || !Hud.IsShipBuildOpen)
        {
            return;
        }

        _shipBuild.Change(changed.Build);
        Hud.ShowShipBuildChange(_shipBuild);
    }

    private void StepShipBuildPart(int slot, int direction)
    {
        if (_shipBuild != null && IsStandingInWorld())
        {
            _connection.Send(_shipBuild.CreateStepCommand((ShipBuildSlot)slot, direction));
        }
    }

    private void BuildShip(string name)
    {
        if (_shipBuild?.CreateBuildCommand(name) is not { } command || !IsStandingInWorld())
        {
            return;
        }

        _connection.Send(command);
        _shipBuild = null;
        Hud.CloseShipBuild();
    }

    private void CancelShipBuild()
    {
        _shipBuild = null;

        if (IsStandingInWorld())
        {
            _connection.Send(new CancelShipBuildCommand());
        }
    }

    private void SelectDockShip(uint npcId, int listType, int shipIndex)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var dockListType = (DockListType)listType;

        if (dockListType == DockListType.Trade)
        {
            _connection.Send(new SelectTradeShipCommand(npcId, shipIndex));
        }
        else if (dockListType == DockListType.Launch)
        {
            _connection.Send(new LaunchShipCommand(npcId, shipIndex));
        }
        else
        {
            _connection.Send(new SelectDockShipCommand(npcId, dockListType, shipIndex));
        }
    }

    private void AddGroundItem(GroundItemAppearedEvent appeared)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (appeared.SceneEvent is not { } sceneEvent)
        {
            GroundItems.Spawn(appeared, FindInSight(appeared.SourceId));

            return;
        }

        if (!_sceneEventTable.TryGetById(sceneEvent.Id, out var entry))
        {
            Log.Warning($"ground item {appeared.WorldId} has scene event {sceneEvent.Id}, which the scene event "
                        + "table does not have, ignored");

            return;
        }

        _sceneEventRegistry.Add(new SceneEventSpot(appeared.WorldId, appeared.Handle, appeared.Position, entry),
            sceneEvent.Name, FindSceneEventModel(appeared));
    }

    private SceneEventModel? FindSceneEventModel(GroundItemAppearedEvent appeared)
    {
        if (_itemTable.TryGetById(appeared.ItemId, out var item) && item.GroundModelPath is { } path)
        {
            return new SceneEventModel(path, MapSpace.ToWorldYaw(appeared.Angle));
        }

        Log.Warning($"scene event {appeared.WorldId} is on item {appeared.ItemId}, which has no ground model");

        return null;
    }

    private void RemoveGroundItem(GroundItemDisappearedEvent disappeared)
    {
        if (IsStandingInWorld())
        {
            _sceneEventRegistry.Remove(disappeared.WorldId);
            GroundItems.Despawn(disappeared.WorldId);
        }
    }

    private void ChangeAreaStates(AreaStatesChangedEvent changed)
    {
        var cellCorner = new Vector2(changed.CellCorner.X, changed.CellCorner.Y);

        Log.Info($"area states of the cell at {cellCorner}: [{string.Join(", ", changed.StateIds)}]");

        if (IsStandingInWorld())
        {
            _areaStateLook.ChangeCell(cellCorner, changed.StateIds);
        }
    }

    private void MoveCharacter(CharacterMovedEvent moved)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (IsMainCharacter(moved.WorldId))
        {
            _predictedMotion.Correct(moved.Points[^1], moved.MoveState);
        }
        else
        {
            _characterRegistry.Find(moved.WorldId)?.StandUp();
            _characterRegistry.MoveAlong(moved.WorldId, moved.Points, moved.MoveState);
        }
    }

    private void ChangeRest(CharacterRestChangedEvent changed)
    {
        if (FindRemoteCharacter(changed.WorldId) is { } character)
        {
            ShowRest(character, changed.IsResting, changed.Angle);
        }
    }

    private void ChangePosture(CharacterPostureChangedEvent changed)
    {
        FindRemoteCharacter(changed.WorldId)?.TakePosture(changed.Posture);
    }

    private Character? FindRemoteCharacter(uint worldId)
    {
        return IsStandingInWorld() && !IsMainCharacter(worldId) ? _characterRegistry.Find(worldId) : null;
    }

    private static void ShowRest(Character character, bool isResting, float angle)
    {
        if (isResting)
        {
            character.Rest(angle);
        }
        else
        {
            character.StandUp();
        }
    }

    private void RecoverFromFailedAction(ActionFailedEvent failed)
    {
        if (IsStandingInWorld() && IsMainCharacter(failed.WorldId))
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
        if (!IsStandingInWorld())
        {
            return;
        }

        if (changed is { Reason: AttributeChangeReason.SkillState, Attributes.Hp: { } hp }
            && _characterRegistry.Find(changed.WorldId) is { } changing)
        {
            ShowDamageNumbers(DamageNumber.ListForChange(changing.State, hp));
        }

        if (changed is { Reason: not AttributeChangeReason.Initial, Attributes.Experience: { } experience }
            && IsMainCharacter(changed.WorldId))
        {
            WriteExperienceGain(_predictedMotion!.Character, experience);
        }

        var character = ChangeCharacterAttributes(changed.WorldId, changed.Attributes, changed.Reason switch
        {
            AttributeChangeReason.Initial => AttributeChangeSource.InitialSync,
            AttributeChangeReason.SkillState => AttributeChangeSource.Skill,
            _ => AttributeChangeSource.Sync,
        });

        if (changed is { Reason: AttributeChangeReason.ItemUse, Attributes: { Hp: not null } or { Sp: not null } }
            && changed.WorldId == _player?.State.WorldId)
        {
            _audio.PlaySound(AudioSystem.PotionSound);
        }

        if (changed.Reason != AttributeChangeReason.Initial && character is { IsDead: false, State.Hp: <= 0 })
        {
            KillCharacter(character, $"an attribute sync of {changed.Reason} with HP {character.State.Hp}");
        }
    }

    private Character? ChangeCharacterAttributes(uint worldId, ChangedAttributes attributes,
        AttributeChangeSource source)
    {
        var character = _characterRegistry.Find(worldId);

        if (character == null)
        {
            return null;
        }

        var showsLevelUp = source != AttributeChangeSource.InitialSync;
        var isFromSkill = source == AttributeChangeSource.Skill;
        var isLevelUp = showsLevelUp && attributes.Level is { } level && level != character.State.Level;
        var isRebirthLevelUp = showsLevelUp && attributes.RebirthLevel is { } rebirthLevel
                                            && rebirthLevel != character.State.RebirthLevel;

        character.ChangeAttributes(attributes);

        if (isLevelUp && !character.IsShip)
        {
            if (isFromSkill || IsMainCharacter(worldId))
            {
                _audio.PlaySound(AudioSystem.LevelUpSound);
            }

            _ = character.PlayEffect(LevelUpEffectId, Character.NoDummy, loops: null);

            if (character == _player)
            {
                Hud.ShowLevelUp(character.State.Level);
            }
        }

        if (isRebirthLevelUp && character.State.RebirthExperience > 0
                             && (isFromSkill ? IsMainCharacter(worldId) : character == _player))
        {
            // TODO: show the rebirth level text and effect 132 (HMAttack.cpp:566-587).
            _audio.PlaySound(AudioSystem.LevelUpSound);
        }

        if (character == _player)
        {
            Hud.SetPlayer(character.State);
        }
        else if (character == _ship)
        {
            Hud.SetShip(character.State);
        }

        if (attributes.MoveSpeed is { } moveSpeed)
        {
            ChangeSpeed(character, moveSpeed);
        }

        return character;
    }

    private void ChangeSpeed(Character character, float moveSpeed)
    {
        if (character == _predictedMotion?.Character)
        {
            _predictedMotion.ChangeSpeed(moveSpeed);
        }
        else
        {
            character.Motion.ChangeSpeed(moveSpeed);
        }
    }

    private void ChangeSkillBag(SkillBagChangedEvent changed)
    {
        if (IsStandingInWorld() && IsOwnCharacter(changed.WorldId))
        {
            _skillBag.Change(changed);
        }
    }

    private void FollowCast(CharacterCastEvent cast)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var character = ChangeCharacterAttributes(cast.WorldId, cast.Attributes, AttributeChangeSource.Skill);

        QueueStateList(cast.WorldId, cast.SkillStates, SkillStateListType.Cast);

        if (character != null && !IsMainCharacter(cast.WorldId))
        {
            character.Attack.Follow(cast, _skillTable.TryGetById(cast.SkillId, out var skill) ? skill : null,
                cast.TargetId is { } targetId ? _characterRegistry.Find(targetId) : null);
        }
    }

    private void ApplyHit(CharacterHitEvent hit)
    {
        if (!IsStandingInWorld() || _characterRegistry.Find(hit.WorldId) is not { } target)
        {
            return;
        }

        var mainCharacter = _predictedMotion.Character;
        var attacker = _characterRegistry.Find(hit.SourceId);

        if (!IsMainCharacter(hit.SourceId))
        {
            attacker?.StandUp();
        }

        if (!mainCharacter.IsDead && HitQueue.KillsOnArrival(hit, mainCharacter.State.WorldId))
        {
            KillCharacter(mainCharacter, $"the hit of {hit.SourceId} on {hit.WorldId} with skill {hit.SkillId}");
        }

        if (attacker == null && _skillTable.TryGetById(hit.SkillId, out var skill)
                             && skill.Impact.Trigger == HitTrigger.Projectile)
        {
            _hitQueue.Hold(hit);
            ShowIncomingProjectile(target, skill, hit);

            return;
        }

        if (attacker?.Attack.LastFightId != hit.FightId && !IsMainCharacter(hit.SourceId)
                                                        && _skillTable.TryGetById(hit.SkillId, out var unseenSkill))
        {
            (attacker ?? target).PlayImpact(unseenSkill.Impact, target, target.Motion.MapPosition);
        }

        _hitQueue.Add(hit);
    }

    private async void ShowIncomingProjectile(Character target, SkillEntry skill, CharacterHitEvent hit)
    {
        await target.PlayIncomingProjectile(skill, new Vector2(hit.SourcePosition.X, hit.SourcePosition.Y));

        _hitQueue.Release(hit);
    }

    private void ShowHits()
    {
        foreach (var hit in _hitQueue.TakeShownHits())
        {
            var target = _characterRegistry.Find(hit.WorldId);
            var attacker = _characterRegistry.Find(hit.SourceId);

            ShowDamageNumbers(DamageNumber.ListForHit(hit, target?.State, attacker?.State,
                _predictedMotion!.Character.State.WorldId));

            if (hit.IsCritical)
            {
                _ = target?.PlayEffect(CriticalEffectId, Character.NoDummy, loops: null);
            }

            ApplyHitResult(hit.WorldId, hit.Target, hit);

            if (hit.KnockBackPosition is { } pushPoint)
            {
                target?.Motion.PushTo(new Vector2(pushPoint.X, pushPoint.Y));
            }

            if (hit.Source is { } source)
            {
                ApplyHitResult(hit.SourceId, source, hit);
            }
        }
    }

    private static Character? FindShownCharacter(Character? character)
    {
        return character != null && IsInstanceValid(character) && character.IsInsideTree() && !character.IsDead
            ? character
            : null;
    }

    private void QueueStateList(uint worldId, IReadOnlyList<CharacterSkillState> states, SkillStateListType type)
    {
        if (!_isLeaving && IsStandingInWorld() && FindInSight(worldId) != null)
        {
            _stateListQueue.Add(worldId, states, type);
        }
    }

    private void ApplyQueuedStateLists()
    {
        foreach (var queued in _stateListQueue.TakeReady())
        {
            FindInSight(queued.WorldId)?.SkillStates.Change(queued.States, queued.Type, DateTime.UtcNow);
        }
    }

    private Character? FindInSight(uint worldId)
    {
        return _characterRegistry.Find(worldId) is { } character && character.IsInsideTree() ? character : null;
    }

    private void FollowSkillStates(Character character)
    {
        if (_stallView.IsOpen && character.State.WorldId == _stallView.SellerId && !IsSelling(character))
        {
            CloseStallView();
        }

        Hud.SetPartyMemberStates(character.State.WorldId, character.SkillStates.States);
        FollowMainCharacterStates(character);
    }

    private void FollowMainCharacterStates(Character character)
    {
        if (character != _predictedMotion?.Character)
        {
            return;
        }

        var states = character.SkillStates.States.Select(state =>
            $"{state.Id} {state.Entry.Name} level {state.Level} "
            + (state.TimeLeft is { } timeLeft ? $"{timeLeft.TotalSeconds:0} s" : "no time"));

        Log.Info($"skill states of {character.State.Name}: [{string.Join(", ", states)}]");

        if (_stateRestrictions!.CanWalk == _canMainCharacterWalk)
        {
            return;
        }

        _canMainCharacterWalk = _stateRestrictions.CanWalk;

        if (_canMainCharacterWalk)
        {
            PlayerController.ResumeHeldWalk();

            return;
        }

        CancelWalksExceptFollow();
        PlayerController.Halt();
    }

    private void ShowPickedCharacters()
    {
        FindMarkedCharacters();
        Nameplates.ChangePicked(FindShownCharacter(PlayerController.HoveredCharacter),
            FindShownCharacter(PlayerAttack.Target), _markedCharacters);
        ChangeHighlighted(FindShownCharacter(PlayerController.HighlightedCharacter));
    }

    private void FindMarkedCharacters()
    {
        _markedCharacters.Clear();

        if (PlayerController.AreaMarker.Area is not { } area)
        {
            return;
        }

        foreach (var character in _characterRegistry.Characters)
        {
            if (FindShownCharacter(character) != null && character.IsBodyShown
                && character.State.ControlType is not (CharacterControlType.Npc or CharacterControlType.NpcEvent)
                && area.Contains(character.Motion.MapPosition))
            {
                _markedCharacters.Add(character);
            }
        }
    }

    private void ChangeHighlighted(Character? character)
    {
        var ended = _highlightedCharacters
            .Where(highlighted => highlighted != character && !_markedCharacters.Contains(highlighted)).ToList();

        foreach (var highlighted in ended)
        {
            _highlightedCharacters.Remove(highlighted);

            if (IsInstanceValid(highlighted))
            {
                highlighted.SetHighlighted(false);
            }
        }

        if (character != null)
        {
            Highlight(character);
        }

        foreach (var marked in _markedCharacters)
        {
            Highlight(marked);
        }
    }

    private void Highlight(Character character)
    {
        if (_highlightedCharacters.Add(character))
        {
            character.SetHighlighted(true);
        }
    }

    private void ShowDamageNumbers(IReadOnlyList<DamageNumber> numbers)
    {
        foreach (var number in numbers)
        {
            _characterRegistry.Find(number.WorldId)?.ShowDamageNumber(number);
        }
    }

    private void ApplyHitResult(uint worldId, HitResult result, CharacterHitEvent hit)
    {
        if (result.Attributes.Experience is { } experience && IsMainCharacter(worldId))
        {
            WriteExperienceGain(_predictedMotion!.Character, experience);
        }

        var character = ChangeCharacterAttributes(worldId, result.Attributes, AttributeChangeSource.Skill);

        if (result.Attributes.Hp is { } hp && _party.ChangeHp(worldId, hp))
        {
            RefreshParty();
        }

        if (result.SkillStates is { } states)
        {
            FindInSight(worldId)?.SkillStates.Change(states, SkillStateListType.Hit, DateTime.UtcNow);
        }

        // TODO: The GM kill Hp_Endure_Dmg sets the HP to 0 with no SetDie, so a die return has no effect (finding 24
        // in docs/protocol/README.md). Add a GM kill on the server that calls SetDie, then check the death window live.
        if (result.IsDead && character is { IsDead: false })
        {
            KillCharacter(character, $"the hit of {hit.SourceId} on {hit.WorldId} with skill {hit.SkillId}",
                worldId == hit.WorldId ? _characterRegistry.Find(hit.SourceId) : null);
        }
    }

    private void WriteExperienceGain(Character character, long experience)
    {
        var lastExperience = character.State.Experience;
        var gain = experience - lastExperience;

        if (character.IsShip)
        {
            _systemFeed.Write(new LocalizedText("ship-info.proficiency-gained",
                new Dictionary<string, object> { ["proficiency"] = gain }));

            return;
        }

        if (gain <= 0)
        {
            return;
        }

        if (lastExperience < ScaledExperienceThreshold && ScaledExperienceThreshold <= experience)
        {
            gain = (experience - ScaledExperienceThreshold) * ExperienceScale
                   + (ScaledExperienceThreshold - lastExperience);
        }
        else if (character.State.Level >= ScaledExperienceLevel)
        {
            gain *= ExperienceScale;
        }

        _systemFeed.Write(new LocalizedText("world.experience-gained",
            new Dictionary<string, object> { ["experience"] = gain }));
    }

    private void KillCharacter(Character character, string cause, Character? attacker = null)
    {
        character.Die();
        ReleaseQuestProgress(character.State.WorldId);

        if (attacker != null && character != _predictedMotion?.Character
                             && _random.NextFloat(1f) < character.Entry.DeathKnockbackChance)
        {
            var position = character.Motion.MapPosition;
            var distance = MinArcDistance + (_random.NextBelow(ArcDistanceSteps) * ArcDistanceStep);

            character.Motion.ArcTo(position + ((position - attacker.Motion.MapPosition).Normalized() * distance));
        }

        if (character == _predictedMotion?.Character)
        {
            Log.Info($"main character died: {character.State.Name} in {cause}");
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
        CloseBank();
        CloseCraftByTrigger();
        CancelWalkRequests();
        Hud.ClosePlayerMenu();
        Hud.CloseFightInvite();
        PlayerController.Release();
        PlayerAttack.Release();

        _deathPrompt.Die(Map.Entry.Name, _ship != null);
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
        _inventory.ChangeFairyCondition(changed);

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
        if (!IsStandingInWorld() || _characterRegistry.Find(changed.WorldId) is not { } character)
        {
            return;
        }

        character.ChangeShipLook(changed.Look);

        if (character == _ship)
        {
            Hud.SetShip(character.State);
        }
    }

    private void ChangeTeamLeader(CharacterTeamLeaderChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeTeamLeader(changed.TeamLeaderId);
        ChangeNameplatePlayer(changed.WorldId);
    }

    private void ChangeShadows()
    {
        var quality = _settings.ShadowQuality;
        var areShadowsOn = quality != ShadowQuality.Off;

        Map.Sun.ShadowEnabled = areShadowsOn;
        Map.Sun.DirectionalShadowMode = quality is ShadowQuality.Medium or ShadowQuality.High
            ? DirectionalLight3D.ShadowMode.Parallel4Splits
            : DirectionalLight3D.ShadowMode.Parallel2Splits;
        _characterRegistry?.ChangeShadowCast(areShadowsOn);
    }

    private void ChangeMountsShown()
    {
        _characterRegistry?.ChangeMountsShown(_settings.AreMountsShown);
    }

    private void ChangePlayerKilling(PlayerKillingChangedEvent changed)
    {
        Log.Info($"player killing flags of {changed.WorldId}: {changed.Flags}");

        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangePlayerKilling(changed.Flags);
        ChangeNameplatePlayer(changed.WorldId);

        var mainCharacter = _predictedMotion.Character;

        _zoneWatcher?.ChangePlayerKilling(mainCharacter.State.PlayerKilling, mainCharacter.Motion.MapPosition);
    }

    private void ChangeSide(SideChangedEvent changed)
    {
        Log.Info($"side of {changed.WorldId}: {changed.Side}");

        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeSide(changed.Side);
        ChangeNameplatePlayer(changed.WorldId);
    }

    private void PlayUseEffects(ItemUsedEvent used)
    {
        if (IsStandingInWorld() && _itemTable.TryGetById(used.ItemId, out var item))
        {
            _characterRegistry.Find(used.WorldId)?.PlayUseEffects(item);
        }
    }

    private void PlayCharacterEffect(CharacterEffectStartedEvent started)
    {
        if (IsStandingInWorld())
        {
            _ = _characterRegistry.Find(started.WorldId)?.PlayEffect(started.EffectId, Character.NoDummy, loops: null);
        }
    }

    private void ChangeGuild(CharacterGuildChangedEvent changed)
    {
        Log.Info($"guild of {changed.WorldId}: {changed.GuildId} {changed.GuildName}");

        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeGuild(changed.GuildId, changed.GuildName, changed.GuildMotto,
            changed.GuildPermission);

        if (!IsOwnCharacter(changed.WorldId))
        {
            return;
        }

        _ship?.ChangeGuild(changed.GuildId, changed.GuildName, changed.GuildMotto, changed.GuildPermission);
        _chat.ChangeGuild(changed.GuildId != 0);
        Hud.SetPlayer(_player.State);
        Hud.SetShip(_ship?.State);
        Hud.ChangeGuildMotto(changed.GuildMotto);
    }

    private void ToggleGuildWindow()
    {
        if (Hud.IsGuildWindowOpen)
        {
            Hud.CloseGuildWindow();
        }
        else if (_player?.State.GuildId is null or 0)
        {
            _systemFeed.Write(new LocalizedText(NotInGuildKey));
        }
        else
        {
            _connection.Send(new ListGuildApplicantsCommand());
        }
    }

    private void SendAndListGuildApplicants(IServerCommand command)
    {
        _connection.Send(command);
        _connection.Send(new ListGuildApplicantsCommand());
    }

    private void ReceiveGuildListPage(GuildListPageReceivedEvent listed)
    {
        if (_guildList.ReceivePage(listed))
        {
            Hud.ShowGuildList(_guildList.Guilds);
        }
    }

    private void ShowGuildWar(GuildWarRanksReceivedEvent listed)
    {
        _guildWar = new GuildWar(listed, _player?.State.GuildName ?? string.Empty);

        Hud.ShowGuildWar(_guildWar);
    }

    private void BidForGuildWarRank(int rank, int bid)
    {
        if (_guildWar?.CreateBid(rank, bid) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void RefreshGuildWindowIf(bool isChanged)
    {
        if (isChanged)
        {
            Hud.RefreshGuildWindow();
        }
    }

    private void StopGuild(GuildStoppedEvent stopped)
    {
        _guildMembers.Clear();
        ClearVault();
        Hud.CloseGuildWindow();
    }

    private void RequestVault()
    {
        if (_player is { } player)
        {
            _connection.Send(new RequestVaultCommand(player.State.WorldId));
        }
    }

    private void ChangeVault(VaultChangedEvent changed)
    {
        _vault.Change(changed);
        Hud.RefreshVault();

        if (IsStandingInWorld())
        {
            PlayBagSound(changed.Sync.Type);
        }
    }

    private void ChangeVaultGold(VaultGoldChangedEvent changed)
    {
        _vault.ChangeGold(changed);
        Hud.RefreshVault();
    }

    private void OpenVaultLog()
    {
        _connection.Send(_vault.Log.Open());
        Hud.RefreshVault();
    }

    private void GoToPreviousVaultLogPage()
    {
        _vault.Log.GoToPreviousPage();
        Hud.RefreshVault();
    }

    private void GoToNextVaultLogPage()
    {
        if (_vault.Log.GoToNextPage() is { } command)
        {
            _connection.Send(command);
        }

        Hud.RefreshVault();
    }

    private void ReceiveVaultLog(VaultLogReceivedEvent received)
    {
        _vault.Log.Receive(received);
        Hud.RefreshVault();
    }

    private void ReceiveVaultLogPage(VaultLogPageReceivedEvent received)
    {
        _vault.Log.ReceivePage(received);
        Hud.RefreshVault();
    }

    private void ClearVault()
    {
        _vault.Clear();
        Hud.RefreshVault();
    }

    private void DepositVaultItem(int bagSlot, int count, int slot)
    {
        SendVaultMove(_vault.Deposit(bagSlot, count, ToChosenSlot(slot), _inventory, _itemTable, out var failure),
            failure);
    }

    private void WithdrawVaultItem(int slot, int count, int bagSlot)
    {
        SendVaultMove(_vault.Withdraw(slot, count, ToChosenSlot(bagSlot), _inventory, _itemTable, out var failure),
            failure);
    }

    private void RearrangeVaultItem(int source, int destination)
    {
        SendVaultMove(_vault.Rearrange(source, destination, _inventory, out var failure), failure);
    }

    private void DepositVaultGold(int gold)
    {
        if (_player is { } player && _vault.DepositGold(gold, player.State.Gold) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void WithdrawVaultGold(int gold)
    {
        if (_player is { } player && _vault.WithdrawGold(gold, player.State.Gold) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SendVaultMove(MoveVaultItemCommand? move, VaultMoveFailure? failure)
    {
        if (move != null)
        {
            _connection.Send(move);
        }
        else if (failure is { } reason)
        {
            _systemFeed.Write(reason switch
            {
                VaultMoveFailure.Waiting => new LocalizedText("error.item.vault-busy", new Dictionary<string, object>
                {
                    ["seconds"] = Math.Max(1, (int)Math.Ceiling(_vault.WaitLeft.TotalSeconds)),
                }),
                VaultMoveFailure.BagLocked => new LocalizedText("error.item.bag-locked"),
                VaultMoveFailure.BagFull => new LocalizedText("error.item.bag-full"),
                VaultMoveFailure.ItemLocked => new LocalizedText("error.item.vault-item-locked"),
                VaultMoveFailure.ItemNotTradable => new LocalizedText("error.item.vault-item-not-tradable"),
                _ => new LocalizedText("error.item.vault-full"),
            });
        }
    }

    private void ChangeNameplatePlayer(uint worldId)
    {
        if (IsOwnCharacter(worldId))
        {
            _characterRegistry.ChangePlayer(_player!.State);
        }
        else if (IsMainCharacter(worldId))
        {
            Nameplates.ChangeMainCharacter(_predictedMotion!.Character);
        }
    }

    private void ChangeParty(PartyChangedEvent changed)
    {
        var wasInParty = _party.Members.Count > 0;

        _party.ChangeMembers(changed);

        var isInParty = _party.Members.Count > 0;

        _chat.ChangeParty(isInParty);
        RefreshParty();
        WritePartyChange(changed, wasInParty, isInParty);
    }

    private void WritePartyChange(PartyChangedEvent changed, bool wasInParty, bool isInParty)
    {
        if (changed.Kind == PartyChangeKind.Kicked)
        {
            WritePartyMemberText("party.kicked", changed.ChangedMemberName);
        }

        if (changed.Kind == PartyChangeKind.Joined)
        {
            if (wasInParty)
            {
                WritePartyMemberText("party.joined", changed.ChangedMemberName);
            }
            else if (isInParty)
            {
                WritePartyMemberText("party.created", changed.Members[0].Name);
            }
        }
        else if (!isInParty)
        {
            _systemFeed.Write(new LocalizedText("party.disbanded"));
        }
        else if (changed.Kind == PartyChangeKind.Left)
        {
            WritePartyMemberText("party.left", changed.ChangedMemberName);
        }
    }

    private void WritePartyMemberText(string key, string memberName)
    {
        _systemFeed.Write(new LocalizedText(key, new Dictionary<string, object> { ["name"] = memberName }));
    }

    private void AddLoggedInGm(GmLoggedInEvent loggedIn)
    {
        if (_gmList.TryAdd(loggedIn.Member))
        {
            WriteGmOnlineState(loggedIn.Member.Name, isOnline: true);
        }
    }

    private void RemoveLoggedOutGm(GmLoggedOutEvent loggedOut)
    {
        if (_gmList.Remove(loggedOut.CharacterId) is { } member)
        {
            WriteGmOnlineState(member.Name, isOnline: false);
        }
    }

    private void ChangeGmOnlineState(GmOnlineStateChangedEvent changed)
    {
        if (_gmList.ChangeOnlineState(changed.CharacterId, changed.IsOnline) is { } member)
        {
            WriteGmOnlineState(member.Name, changed.IsOnline);
        }
    }

    private void WriteGmOnlineState(string gmName, bool isOnline)
    {
        _systemFeed.Write(new LocalizedText(isOnline ? "friends.gm-logged-in" : "friends.gm-logged-out",
            new Dictionary<string, object> { ["name"] = gmName }));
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

        foreach (var member in _party.Members)
        {
            Hud.SetPartyMemberStates(member.CharacterId, FindInSight(member.CharacterId)?.SkillStates.States ?? []);
        }
    }

    private void ChangeBag(BagChangedEvent changed)
    {
        if (changed.WorldId != _player?.State.WorldId)
        {
            if (IsOwnShip(changed.WorldId))
            {
                Hud.ShowCargo(_shipCargo.Change(changed));
                PlayBagSound(changed.Sync.Type);
            }

            return;
        }

        WriteObtainedItems(changed.Sync);

        if (_inventory.ChangeBag(changed) is { } nextSortMove)
        {
            _connection.Send(nextSortMove);
        }

        _blacksmith.ClearChangedItems(_inventory);
        _craft.ClearChangedItems(_inventory);
        _stallSetup.RemoveChangedItems(_inventory.Bag);

        foreach (var command in _questLog.SyncItemObjectives(_inventory.CountInBag))
        {
            _connection.Send(command);
        }

        _hotbar.FollowBag(changed.Sync.Type);
        RefreshInventory();
        PlayBagSound(changed.Sync.Type);
    }

    private void ChangeBagCapacity(BagCapacityChangedEvent changed)
    {
        _inventory.ChangeBagCapacity(changed);
        RefreshInventory();
    }

    private void PlayBagSound(BagSyncType type)
    {
        var sound = type switch
        {
            BagSyncType.Initial or BagSyncType.Attribute or BagSyncType.Equip => null,
            BagSyncType.Pick or BagSyncType.Throw => AudioSystem.ItemPickOrThrowSound,
            _ => AudioSystem.BagChangeSound,
        };

        _audio.PlaySound(sound);
    }

    private void WriteObtainedItems(BagSync sync)
    {
        var key = sync.Type switch
        {
            BagSyncType.Pick => "inventory.obtained.pick",
            BagSyncType.System => "inventory.obtained.system",
            BagSyncType.Trade => "inventory.obtained.trade",
            BagSyncType.ForgeSuccess => "inventory.obtained.forge-success",
            BagSyncType.ForgeFailure => "inventory.obtained.forge-failure",
            _ => null,
        };

        if (key == null)
        {
            return;
        }

        foreach (var slot in sync.Slots)
        {
            if (slot.Item is not { } item || slot.Index < 0 || slot.Index >= _inventory.Bag.Count
                || !_itemTable.TryGetById(item.ItemId, out var entry))
            {
                continue;
            }

            var lastCount = _inventory.Bag[slot.Index] is { } held && held.ItemId == item.ItemId ? held.Count : 0;
            var obtainedCount = item.Count - lastCount;

            if (obtainedCount > 0)
            {
                _systemFeed.Write(new LocalizedText(key,
                    new Dictionary<string, object> { ["name"] = entry.Name, ["count"] = obtainedCount }));
            }
        }
    }

    private void ChangeTemporaryBag(TemporaryBagChangedEvent changed)
    {
        _inventory.ChangeTemporaryBag(changed);
        RefreshInventory();
        PlayBagSound(changed.Sync.Type);
    }

    private void ChangeBagLock(BagLockReportedEvent reported)
    {
        var result = _inventory.ChangeBagLock(reported);

        SendChangedHotbarSlots();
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
        if (_stateRestrictions is { CanUseItems: false })
        {
            _systemFeed.Write(new LocalizedText("inventory.item-use-stopped"));

            return;
        }

        var now = DateTime.UtcNow;

        if (source >= 0 && source < _inventory.Bag.Count && _inventory.Bag[source] is { } bagItem
            && _inventory.CooldownTimeLeftOf(bagItem.ItemId, now) is { Ticks: > 0 } cooldownLeft)
        {
            _systemFeed.Write(new LocalizedText("inventory.item-cooldown",
                new Dictionary<string, object> { ["seconds"] = (int)cooldownLeft.TotalSeconds + 1 }));

            return;
        }

        if (_inventory.FindBagSkillId(source, _itemTable) is { } skillId)
        {
            if (IsStandingInWorld())
            {
                PlayerAttack.UseSkillItem(skillId);
            }
        }
        else if (_inventory.UseBagItem(source, _itemTable, now) is { } command)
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

    private void UseHotbarItem(int source, bool isSecondSlot)
    {
        if (_inventory.EquipBagItem(source, _itemTable, isSecondSlot) is { } command)
        {
            _connection.Send(command);
        }
        else
        {
            UseBagItem(source);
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

        var dropPosition = ToContractPoint(_predictedMotion.Character.Motion.MapPosition);

        if (_inventory.ThrowBagItem(source, count, dropPosition, _itemTable) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void ReportItemActionFailure(ItemActionFailedEvent failed)
    {
        _inventory.FailItemAction();
        SendChangedHotbarSlots();
        _systemFeed.Write(ItemActionFailureText.Describe(failed.Failure));
        RefreshInventory();
    }

    private void SendChangedHotbarSlots()
    {
        if (IsStandingInWorld())
        {
            _hotbar.SendChangedSlots();
        }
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
        _inviteQueue.AddInvite(InviteKind.Party, invited.InviterId, invited.InviterName, DateTime.UtcNow);
        RefreshInvites();
    }

    private void HandleInviteEnded(PartyInviteEndedEvent ended)
    {
        var key = ended.Reason switch
        {
            PartyInviteEndReason.Busy => "party.invite.ended.busy",
            PartyInviteEndReason.Timeout => "party.invite.ended.timeout",
            PartyInviteEndReason.InviterOffline => "party.invite.ended.inviter-offline",
            PartyInviteEndReason.PartyFull => "party.invite.ended.party-full",
            PartyInviteEndReason.Cancelled => "party.invite.ended.cancelled",
            _ => null,
        };

        if (key != null)
        {
            _systemFeed.Write(new LocalizedText(key));
        }

        _inviteQueue.RemoveInvite(InviteKind.Party, ended.InviterId);
        RefreshInvites();
    }

    private void RemoveExpiredTradeRequests()
    {
        if (_tradeSession.RemoveExpiredRequests(DateTime.UtcNow))
        {
            RefreshInvites();
        }
    }

    private void RefreshInvites()
    {
        Hud.ShowInvites(_inviteQueue.Invites);
    }

    private void AcceptInvite(InviteKind kind, uint inviterId)
    {
        if (kind == InviteKind.Trade)
        {
            _connection.Send(_tradeSession.Accept(inviterId));
        }
        else
        {
            _connection.Send(new AcceptInviteCommand(inviterId));
            _inviteQueue.RemoveInvite(InviteKind.Party, inviterId);
        }

        RefreshInvites();
    }

    private void DeclineInvite(InviteKind kind, uint inviterId)
    {
        if (kind == InviteKind.Trade)
        {
            _tradeSession.Decline(inviterId);
        }
        else
        {
            _connection.Send(new DeclineInviteCommand(inviterId));
            _inviteQueue.RemoveInvite(InviteKind.Party, inviterId);
        }

        RefreshInvites();
    }

    private void ReceiveTradeRequest(TradeRequestedEvent requested)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (_characterRegistry.Find(requested.RequesterId) is not { } requester)
        {
            Log.Info($"trade request from {requested.RequesterId} dropped, the requester is not in sight");

            return;
        }

        if (_tradeSession.Request(requested, requester.State.Name, DateTime.UtcNow))
        {
            RefreshInvites();
        }
        else
        {
            Log.Info($"trade request of kind {requested.Kind} from {requested.RequesterId} dropped");
        }
    }

    private void RequestTrade(uint targetId)
    {
        if (!IsStandingInWorld() || _tradeSession.IsOpen || _characterRegistry.Find(targetId) is not { } target)
        {
            return;
        }

        switch (CheckTradeRequest(target))
        {
            case TradeRequestBlock.None:
                StandUp();
                CancelWalkRequests();
                RunTradeRequestStep(_tradeRequest.Start(targetId,
                    ToContractPoint(_predictedMotion.Character.Motion.MapPosition),
                    ToContractPoint(target.Motion.MapPosition)));
                break;
            case TradeRequestBlock.NotOnLand:
                _systemFeed.Write(new LocalizedText("trade.request.not-on-land"));
                break;
            case TradeRequestBlock.LowLevel:
                _systemFeed.Write(new LocalizedText("trade.request.low-level"));
                break;
        }
    }

    private void OpenTrade(TradeStartedEvent started)
    {
        Log.Info($"trade of kind {started.Kind} started, requester {started.RequesterId}, "
                 + $"acceptor {started.AcceptorId}");

        EndFollow();
        _tradeSession.Open(started, _player!.State.WorldId);
        RefreshInvites();
        Hud.ClosePlayerMenu();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        Hud.OpenTrade(_tradeSession, _player.State.Name,
            _characterRegistry.Find(_tradeSession.PartnerId)?.State.Name ?? string.Empty);
    }

    private void CancelTrade()
    {
        SendTradeCommand(_tradeSession.Cancel());
    }

    private void SendTradeCommand(IServerCommand? command)
    {
        if (command == null)
        {
            return;
        }

        _connection.Send(command);
        Hud.RefreshTrade();
    }

    private void RefreshTradeIf(bool isChanged)
    {
        if (isChanged)
        {
            Hud.RefreshTrade();
        }
    }

    private void CloseTrade(TradeCancelledEvent cancelled)
    {
        Hud.CloseTrade();

        if (!IsStandingInWorld())
        {
            _tradeSession.Leave();

            return;
        }

        _systemFeed.Write(_tradeSession.Close(cancelled, _player!.State.WorldId));
    }

    private void FinishTrade(TradeFinishedEvent finished)
    {
        var freeBagSlots = _inventory.Bag.Take(_inventory.BagCapacity).Count(item => item == null);
        var outcome = _tradeSession.Finish(finished, freeBagSlots);

        Hud.CloseTrade();

        if (outcome.BagWarning is { } bagWarning)
        {
            _systemFeed.Announce(bagWarning);
        }

        _systemFeed.Write(outcome.Result);
    }

    private TradeRequestBlock CheckTradeRequest(Character target)
    {
        return TradeRequest.FindBlock(_ship != null, target.IsShip, _player!.State.Level, Map.Entry.Name);
    }

    private bool CanOpenPlayerMenu()
    {
        return IsStandingInWorld() && !_tradeSession.IsOpen && !_bank.IsOpen;
    }

    private void OpenPlayerMenu(Character target, Vector2 position)
    {
        if (CanOpenPlayerMenu())
        {
            var mainCharacter = _predictedMotion!.Character;
            var canTrade = CheckTradeRequest(target) == TradeRequestBlock.None;

            Hud.OpenPlayerMenu(mainCharacter.State, target.State, _canParty, canTrade, IsSelling(mainCharacter),
                IsSelling(target), FindFollowTarget(target.State.WorldId)?.State.WorldId, position);
        }
    }

    private void OpenOwnMenu(Vector2 position)
    {
        if (CanOpenPlayerMenu())
        {
            var mainCharacter = _predictedMotion!.Character;

            Hud.OpenPlayerMenu(mainCharacter.State, mainCharacter.State, _canParty, false, IsSelling(mainCharacter),
                IsSelling(mainCharacter), null, position);
        }
    }

    private void OpenPartyMemberMenu(uint characterId, Vector2 position)
    {
        if (CanOpenPlayerMenu()
            && _party.Members.FirstOrDefault(member => member.CharacterId == characterId) is { } member)
        {
            var followTarget = FindPartyMemberInSight(characterId) is { } character
                ? FindFollowTarget(character.State.WorldId)
                : null;

            Hud.OpenPartyMemberMenu(member, _party.IsPlayerLeader, _canParty, followTarget?.State.WorldId, position);
        }
    }

    private void OpenNameMenu(string playerName, Vector2 position)
    {
        if (CanOpenPlayerMenu())
        {
            Hud.OpenNameMenu(playerName, _party, _canParty, position);
        }
    }

    private void AskToFight(FightKind kind, uint targetId, int targetHandle)
    {
        _askedFightKind = kind;

        Log.Info($"fight ask {kind} to {targetId}");
        _connection.Send(new FightAskCommand(kind, targetId, targetHandle));
    }

    private void OpenFightInvite(FightInvitedEvent invited)
    {
        Log.Info($"fight invite of {string.Join(", ", invited.InviterSide.Select(member => member.Name))} "
                 + $"against {string.Join(", ", invited.TargetSide.Select(member => member.Name))}");

        if (!IsStandingInWorld())
        {
            return;
        }

        var playerName = _player.State.Name;
        var isInviter = invited.InviterSide.FirstOrDefault()?.Name == playerName;
        var kindByMemberCount = invited is { InviterSide.Count: 1, TargetSide.Count: 1 }
            ? FightKind.Duel
            : FightKind.PartyFight;
        var kind = isInviter ? _askedFightKind ?? kindByMemberCount : kindByMemberCount;

        if (isInviter)
        {
            _askedFightKind = null;
            _connection.Send(new FightAnswerCommand(true));
        }

        Hud.OpenFightInvite(invited, kind, isInviter, playerName);
    }

    private void InviteToParty(string characterName)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (_player.State.Level < PartyInviteLevel)
        {
            _systemFeed.Write(new LocalizedText("party.invite.low-level"));

            return;
        }

        _connection.Send(new InviteToPartyCommand(characterName));
    }

    private void ToggleRest()
    {
        if (IsSelling(_player!))
        {
            return;
        }

        if (_ship == null)
        {
            EndFollow();
        }

        var mainCharacter = _predictedMotion!.Character;

        var step = _mainCharacterPose.ToggleRest((int)mainCharacter.Motion.Yaw, _ship != null,
            _predictedMotion.IsMoving, _predictedMotion.CanMove);

        if (step == MainCharacterPoseStep.None)
        {
            return;
        }

        CancelWalkRequests();
        RunMainCharacterPoseStep(step);
    }

    private void TurnInRest(Vector2 point)
    {
        if (IsStandingInWorld())
        {
            RunMainCharacterPoseStep(_mainCharacterPose.TurnInRest(
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition), ToContractPoint(point)));
        }
    }

    private void StandUp()
    {
        RunMainCharacterPoseStep(_mainCharacterPose.StandUp((int)_predictedMotion!.Character.Motion.Yaw));
    }

    private void RunMainCharacterPoseStep(MainCharacterPoseStep step)
    {
        var mainCharacter = _predictedMotion!.Character;

        if (step.Rest is { } rest)
        {
            _connection.Send(rest);
            ShowRest(mainCharacter, rest.IsResting, rest.Angle);
        }

        if (step.ReturnPoint is { } returnPoint)
        {
            _connection.Send(new StopMoveCommand());
            mainCharacter.StandUp();
            _predictedMotion.ReturnTo(ToMapPoint(returnPoint));
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveOnCompletePath(ToMapPoint(walkTarget));
        }

        if (step.Posture is { } posture)
        {
            _connection.Send(posture);
            mainCharacter.TakePosture(posture.Posture);
        }
    }

    private void ClickPostureObject(PlacedPostureObject postureObject)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var mainCharacter = _predictedMotion.Character;
        var posture = postureObject.ToPosture();

        var step = _mainCharacterPose.TakePosture(posture, mainCharacter.Entry.Size.Radius, _ship != null,
            IsAnchorTaken(mainCharacter, ToMapPoint(posture.Position)));

        if (step == MainCharacterPoseStep.None)
        {
            return;
        }

        CancelWalkRequests();
        RunMainCharacterPoseStep(step);
    }

    private bool IsAnchorTaken(Character mainCharacter, Vector2 anchor)
    {
        return _characterRegistry.Characters.Any(character => character != mainCharacter && character.IsInsideTree()
                                                              && character.Motion.MapPosition.DistanceTo(anchor)
                                                              < AnchorTolerance);
    }

    private void ClickGround()
    {
        StandUp();
        CancelWalkRequests();
    }

    private void OpenMonsterInfo(CharacterEntry monster)
    {
        Hud.ShowMonsterInfo(monster);

        _connection.Send(new RequestDropRateCommand());
        _connection.Send(new RequestExperienceRateCommand());
    }

    private void ClickTarget()
    {
        if (IsStandingInWorld())
        {
            StandUp();
            CancelWalkRequests();
        }
    }

    private void UseSkill(int skillId)
    {
        if (IsStandingInWorld())
        {
            PlayerAttack.UseSkill(skillId);
        }
    }

    private void ClickNpc(uint npcId)
    {
        if (IsStandingInWorld() && _stateRestrictions is { CanTalkToNpcs: true }
                                && _characterRegistry.Find(npcId) is { } npc)
        {
            StandUp();
            CancelWalkRequests();
            RunNpcDialogRequestStep(_npcDialogRequest.Start(npcId,
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition), ToContractPoint(npc.Motion.MapPosition)));
        }
    }

    private void ClickSceneEvent(uint worldId)
    {
        if (!IsStandingInWorld() || !_sceneEventRegistry.TryGetById(worldId, out var spot))
        {
            return;
        }

        StandUp();
        CancelWalkRequests();

        var mainCharacter = _predictedMotion.Character;

        RunSceneEventRequestStep(_sceneEventRequest.Start(mainCharacter.State.WorldId, spot,
            ToContractPoint(mainCharacter.Motion.MapPosition), _ship != null, _predictedMotion.IsMoving));
    }

    private void RunSceneEventRequestStep(SceneEventRequestStep step)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (step.TriggeredSpot is { } spot)
        {
            if (spot.Entry.EffectId is { } effectId)
            {
                _ = _predictedMotion.Character.PlayEffect(effectId, Character.NoDummy, loops: null);
            }

            _positionalSound.Play(spot.Entry.SoundPath, ToMapPoint(spot.Position));
        }

        if (step.Trigger is { } trigger)
        {
            _connection.Send(trigger);
        }

        if (step.EntityTrigger is { } entityTrigger)
        {
            _connection.Send(entityTrigger);
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveOnCompletePath(ToMapPoint(walkTarget));
        }
    }

    private void WalkToMapPoint(Vector2 mapPoint)
    {
        if (!IsStandingInWorld() || _inputGate.IsBlocked)
        {
            return;
        }

        StartNavigator(mapPoint);
    }

    private float FindCameraYaw()
    {
        var forward = -Camera.GlobalBasis.Z;

        return MapSpace.ToMapYaw(Mathf.Atan2(forward.X, forward.Z));
    }

    private IReadOnlyList<MapCharacter> FindMapCharacters(Character mainCharacter)
    {
        _mapCharacters.Clear();

        foreach (var character in _characterRegistry.Characters)
        {
            if (character != mainCharacter && character != _player && character.IsInsideTree()
                && !(character.IsDead && !character.IsBodyShown))
            {
                _mapCharacters.Add(new MapCharacter(character.State, character.Motion.MapPosition,
                    _sceneEventRegistry.TryGetById(character.State.WorldId, out _)));
            }
        }

        return _mapCharacters;
    }

    private void CancelWalkRequests()
    {
        CancelWalksExceptFollow();
        CancelFollow();
    }

    private void CancelWalksExceptFollow()
    {
        StopNavigator();
        _npcDialogRequest.Cancel();
        _sceneEventRequest.Cancel();
        _tradeRequest.Cancel();
        _stallRequest.Cancel();
        GroundItemCollector.Cancel();
    }

    private void ClickGroundItem(uint worldId)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        StandUp();
        CancelWalkRequests();
        GroundItemCollector.Collect(worldId, _predictedMotion);
    }

    private void WalkToGroundItem(Vector2 groundPoint)
    {
        if (IsStandingInWorld())
        {
            _predictedMotion.MoveTo(groundPoint);
        }
    }

    private void PickUpGroundItem(uint worldId, int handle)
    {
        if (IsStandingInWorld())
        {
            _connection.Send(new PickUpItemCommand(_predictedMotion.Character.State.WorldId, worldId, handle));
        }
    }

    private void PickUpAllGroundItems()
    {
        if (IsStandingInWorld())
        {
            GroundItemCollector.CollectAll(_predictedMotion);
        }
    }

    private void ChangeLootFilter(int itemId, bool isShown)
    {
        if (_itemTable.TryGetById(itemId, out var item))
        {
            _systemFeed.Write(new LocalizedText(
                isShown ? "ground-items.loot-filter.shown" : "ground-items.loot-filter.hidden",
                new Dictionary<string, object> { ["name"] = item.Name }));
        }

        if (isShown)
        {
            _settings.RemoveFilteredItem(itemId);
        }
        else
        {
            _settings.AddFilteredItem(itemId);
        }

        GroundItems.ApplyLootFilter();
    }

    private static bool IsSelling(Character character)
    {
        return StallStand.FindLevel(character.SkillStates) != null;
    }

    private void OpenStallSetup(int level)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        EndFollow();
        _stallView.Close();
        _stallSetup.Begin(level);
        CloseBank();
        Hud.ClosePlayerMenu();
        Hud.OpenStallSetup(_stallSetup, _player.State.Name);
    }

    private void PutStallItem(int slot, int bagSlot, int count, long price)
    {
        if (bagSlot < 0 || bagSlot >= _inventory.BagCapacity || _inventory.Bag[bagSlot] is not { } instance
            || !_itemTable.TryGetById(instance.ItemId, out var item)
            || !_stallSetup.CanPut(slot, bagSlot, instance, item))
        {
            return;
        }

        _stallSetup.Put(slot, bagSlot, instance, count, price);
        Hud.RefreshStallSetup();
    }

    private void RefreshStallSetupIf(bool isChanged)
    {
        if (isChanged)
        {
            Hud.RefreshStallSetup();
        }
    }

    private void SetUpStall(string name)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var step = _stallSetup.SetUp(name, _nameFilterTable);

        if (step.Failure is { } failure)
        {
            Hud.ShowStallSetupFailure(_localizer.Text(failure));
        }

        if (step.Command is not { } command)
        {
            return;
        }

        CancelWalkRequests();
        PlayerAttack.Stop();
        _predictedMotion.Stop();

        Log.Info($"stall setup '{command.Name}' with {command.Items.Count} items");
        _connection.Send(command);
    }

    private void OpenStall(StallOpenedEvent opened)
    {
        if (!IsStandingInWorld() || opened.SellerId != _player.State.WorldId)
        {
            return;
        }

        _stallSetup.Open();
        Hud.RefreshStallSetup();
    }

    private void StartStallOfflineMode()
    {
        if (!IsStandingInWorld() || _stallSetup.StartOfflineMode() is not { } command)
        {
            return;
        }

        Log.Info("stall offline mode requested");
        _connection.Send(command);
        Hud.WaitForStallOfflineMode();
    }

    private void CloseStall()
    {
        var command = _stallSetup.Close();

        Hud.CloseStallSetup();

        if (command == null || !IsStandingInWorld())
        {
            return;
        }

        _player.StallStand.StandUp();
        _connection.Send(command);
    }

    private void CloseStallByServer(StallClosedEvent closed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (closed.SellerId == _player.State.WorldId)
        {
            _stallSetup.End();
            Hud.CloseStallSetup();
        }

        if (_stallView.CloseFor(closed.SellerId))
        {
            Hud.CloseStallView();
            _systemFeed.Announce(new LocalizedText("stall.closed-by-seller", new Dictionary<string, object>
            {
                ["name"] = _characterRegistry.Find(closed.SellerId)?.State.Name ?? string.Empty,
            }));
        }
    }

    private void SellStallItem(StallItemSoldEvent sold)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (sold.SellerId == _player.State.WorldId && _stallSetup.Sell(sold.Slot, sold.Count))
        {
            Hud.RefreshStallSetup();
        }

        if (_stallView.Sell(sold))
        {
            Hud.RefreshStallView();
        }
    }

    private void RequestStallView(uint sellerId)
    {
        if (!IsStandingInWorld() || sellerId == _player.State.WorldId || IsSelling(_player)
            || _characterRegistry.Find(sellerId) is not { } seller || !IsSelling(seller))
        {
            return;
        }

        StandUp();
        CancelWalkRequests();
        var playerPosition = ToContractPoint(_predictedMotion.Character.Motion.MapPosition);

        RunStallRequestStep(_stallRequest.Start(sellerId, playerPosition, ToContractPoint(seller.Motion.MapPosition)));
    }

    private void RunStallRequestStep(StallRequestStep step)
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
            _predictedMotion.Character.Motion.FaceToward(ToMapPoint(faceTarget));
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveTo(ToMapPoint(walkTarget));
        }
    }

    private System.Numerics.Vector2? FindSellerPosition(uint sellerId)
    {
        return _characterRegistry.Find(sellerId) is { } seller && IsSelling(seller)
            ? ToContractPoint(seller.Motion.MapPosition)
            : null;
    }

    private void ShowStall(StallShownEvent shown)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        Log.Info($"stall '{shown.Name}' of {shown.SellerId} shown with {shown.Items.Count} items");

        _stallSetup.End();
        _stallView.Open(shown);
        CloseBank();
        Hud.ClosePlayerMenu();
        Hud.OpenStallView(_stallView, _characterRegistry.Find(shown.SellerId)?.State.Name ?? string.Empty);
    }

    private void BuyStallItem(int slot, int count, int bagSlot)
    {
        if (_stallView.Buy(slot, count, bagSlot).Command is { } command)
        {
            _connection.Send(command);
        }
    }

    private void CloseStallView()
    {
        _stallView.Close();
        Hud.CloseStallView();
    }

    private void LeaveStall()
    {
        _stallSetup.End();
        _stallView.Close();
        _stallRequest.Cancel();
        Hud.CloseStallSetup();
        Hud.CloseStallView();
    }

    private void ToggleStallSigns()
    {
        var areShown = !_characterRegistry.AreStallsShown;

        _characterRegistry.ChangeStallsShown(areShown);
        _systemFeed.Write(new LocalizedText(areShown ? "stall.signs-shown" : "stall.signs-hidden"));
    }

    private void ToggleAutoPick()
    {
        PickUpAllGroundItems();

        GroundItemCollector.IsAutoPickOn = !GroundItemCollector.IsAutoPickOn;

        _systemFeed.Write(new LocalizedText(GroundItemCollector.IsAutoPickOn
            ? "ground-items.auto-pick-on"
            : "ground-items.auto-pick-off"));
    }

    private void ShowNpcDialogPage(NpcDialogPageShownEvent shown)
    {
        var npcName = IsStandingInWorld() ? _characterRegistry.Find(shown.NpcId)?.State.Name : null;

        _npcDialog.SetPage(shown, npcName ?? string.Empty);
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void ReopenNpcDialogPage(uint npcId)
    {
        if (IsStandingInWorld())
        {
            _talkedNpcId = npcId;
            _connection.Send(new OpenNpcDialogCommand(npcId));
        }
    }

    private void ShowQuestPage(QuestPageShownEvent shown)
    {
        if (_npcDialog.SetQuestPage(shown))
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

    private void SendChat(ChatChannel channel, string text)
    {
        IServerCommand command = channel switch
        {
            ChatChannel.Local => new SendLocalMessageCommand(text),
            ChatChannel.Party => new SendPartyMessageCommand(text),
            ChatChannel.Guild => new SendGuildMessageCommand(text),
            ChatChannel.World => new SendWorldMessageCommand(text),
            ChatChannel.Trade => new SendTradeMessageCommand(text),
            _ => throw new ArgumentOutOfRangeException(nameof(channel), channel, "the chat cannot send to this channel")
        };

        _connection.Send(command);
    }

    private void AddLocalMessage(LocalMessageReceivedEvent received)
    {
        var speaker = _characterRegistry.Find(received.SpeakerWorldId);

        if (!IsStandingInWorld() || speaker == null)
        {
            return;
        }

        if (_chat.Add(new ChannelChatMessage(ChatChannel.Local, speaker.State.PlayerName, received.Text)))
        {
            SpeechBubbles.Show(speaker.Nameplate, received.Text);
        }
    }

    private void AddPartyMessage(PartyMessageReceivedEvent received)
    {
        if (_party.FindName(received.SenderCharacterId) is not { } senderName)
        {
            Log.Info($"party message of {received.SenderCharacterId}, who is not in the party, dropped");

            return;
        }

        _chat.Add(new ChannelChatMessage(ChatChannel.Party, senderName, received.Text));
    }

    private void ReceiveSystemMessage(SystemMessageReceivedEvent received)
    {
        _systemFeed.Write(received.Text);
        StopNpcDialogWait();
        RefreshCraftWhen(_craft.ReceiveNotice());
    }

    private void ReceiveScreenNotice(ScreenNoticeReceivedEvent received)
    {
        _systemFeed.Announce(received.Text);
        StopNpcDialogWait();
    }

    private void StopNpcDialogWait()
    {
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

        if (_questPins.UnpinMissingQuests(_questLog.Quests))
        {
            SaveQuestPins();
        }

        RefreshQuestLog();
    }

    private void AddQuest(QuestLogAddedEvent added)
    {
        var isNew = _questLog.Find(added.QuestId) == null;

        _connection.Send(_questLog.Add(added));

        if (isNew && _questPins.PinAcceptedQuest(added.QuestId))
        {
            SaveQuestPins();
        }

        RefreshQuestLog();
    }

    private void ToggleQuestPin(int questId)
    {
        var isChanged = _questPins.IsPinned(questId) ? _questPins.Unpin(questId) : _questPins.Pin(questId);

        if (isChanged)
        {
            SaveQuestPins();
            RefreshQuestLog();
        }
    }

    private void ChangeQuestAutoPin(bool isOn)
    {
        _questPins.ChangeAutoPin(isOn);
        _settings.ChangeQuestAutoPin(_serverAddress, isOn);
        RefreshQuestLog();
    }

    private void SaveQuestPins()
    {
        _settings.ChangePinnedQuestIds(_serverAddress, _payload.EnteredMap.Character.Name, _questPins.PinnedQuestIds);
    }

    private void ChangeQuestMark(NpcQuestMarkChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        _characterRegistry.Find(changed.WorldId)?.ChangeQuestMark(changed.Mark);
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

        if (_questPins.UnpinRemovedQuest(removed.QuestId, _questLog.Quests))
        {
            SaveQuestPins();
        }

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

        if (!IsStandingInWorld())
        {
            return;
        }

        if (_questProgressAnnouncer.Receive(changed, PlayerAttack.Target?.State) is { } text)
        {
            _systemFeed.Announce(text);
        }

        if (changes.Count > 0)
        {
            RefreshQuestLog();
            Hud.FlashQuestProgress(changes);
        }
    }

    private void ReleaseQuestProgress(uint worldId)
    {
        foreach (var text in _questProgressAnnouncer.Release(worldId))
        {
            _systemFeed.Announce(text);
        }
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
            Hud.SetQuestLog(_questLog, _questPins);
            Hud.SetQuestPoints(_linkPlaces.ListQuestPoints(_questLog.Quests, Map.Entry.DisplayName, FindAreaIdAt)
                .Select(ToMapPoint)
                .ToList());
        }
    }

    private void CloseNpcDialogByServer(NpcDialogClosedEvent closed)
    {
        _npcDialog.CloseByServer(closed);
        Hud.ShowNpcDialog(_npcDialog);

        if (_npcShop.IsOpen && closed.NpcId == _npcShop.NpcId)
        {
            Hud.CloseNpcShop();
        }

        if (_seaTrade.IsOpen && closed.NpcId == _seaTrade.NpcId)
        {
            Hud.CloseSeaTrade();
        }

        if (_blackMarket.IsOpen && closed.NpcId == _blackMarket.NpcId)
        {
            Hud.CloseBlackMarket();
        }

        if (_blacksmith.IsOpen && closed.NpcId == _blacksmith.NpcId)
        {
            CloseBlacksmith();
        }

        if (_craft.IsOpen && closed.NpcId == _craft.NpcId)
        {
            CloseCraftByTrigger();
        }
    }

    private void ChangeBank(BankChangedEvent changed)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (_bank.Change(changed))
        {
            OpenBank();
        }
        else
        {
            Hud.RefreshBank();
        }

        PlayBagSound(changed.Sync.Type);
    }

    private void OpenBank()
    {
        CloseNpcDialog();
        CloseBlacksmith();
        CloseCraftByTrigger();
        CloseStallView();
        _castCheck?.IsBankOpen = true;
        Hud.OpenBank(_bank);
    }

    private void CloseBank()
    {
        if (_player != null && _bank.Close(_player.State.WorldId) is { } command)
        {
            _connection.Send(command);
        }

        CloseBankWithoutSend();
    }

    private void CloseBankWithoutSend()
    {
        _bank.CloseWithoutCommand();
        _castCheck?.IsBankOpen = false;
        Hud.CloseBank();
    }

    private static int? ToChosenSlot(int slot)
    {
        return slot == StorageGrid.NoChosenSlot ? null : slot;
    }

    private void DepositBankItem(int bagSlot, int count, int slot)
    {
        if (_bank.IsOpen)
        {
            SendBankMove(_bank.Storage.Deposit(bagSlot, count, ToChosenSlot(slot), _inventory, _itemTable,
                out var failure), failure);
        }
    }

    private void WithdrawBankItem(int slot, int count, int bagSlot)
    {
        if (_bank.IsOpen)
        {
            SendBankMove(_bank.Storage.Withdraw(slot, count, ToChosenSlot(bagSlot), _inventory, _itemTable,
                out var failure), failure);
        }
    }

    private void RearrangeBankItem(int source, int destination)
    {
        if (_bank.IsOpen)
        {
            SendBankMove(_bank.Storage.Rearrange(source, destination, _inventory, out var failure), failure);
        }
    }

    private void SendBankMove(StorageMove? move, StorageMoveFailure? failure)
    {
        if (move != null)
        {
            _connection.Send(new MoveBankItemCommand(_player!.State.WorldId, move));
        }
        else if (failure is { } reason)
        {
            _systemFeed.Write(new LocalizedText(reason switch
            {
                StorageMoveFailure.BagLocked => "error.item.bag-locked",
                StorageMoveFailure.BagFull => "error.item.bag-full",
                _ => "error.item.bank-full",
            }));
        }
    }

    private void OpenNpcShop(NpcShopOpenedEvent opened)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        CloseNpcDialog();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        _npcShop.Open(opened, _characterRegistry.Find(opened.NpcId)?.State.Name ?? string.Empty);
        Hud.OpenNpcShop(_npcShop);
    }

    private void CloseNpcShopByDistance()
    {
        if (IsStandingInWorld() && _npcShop.CloseByDistance(
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition), FindNpcPosition(_npcShop.NpcId)))
        {
            Hud.CloseNpcShop();
        }
    }

    private void BuyShopItem(int shopItemIndex, int bagSlot, int count)
    {
        if (IsStandingInWorld() && _npcShop.Buy(shopItemIndex, bagSlot, count) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SellBagItem(int bagSlot, int count)
    {
        if (IsStandingInWorld() && _npcShop.Sell(bagSlot, count, _inventory) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void StartRepair(ItemRepairStartedEvent started)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        CloseNpcDialog();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        Hud.StartRepair();
    }

    private void RepairItem(ItemPlace place, int slot)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var character = _predictedMotion.Character.State;

        if (place == ItemPlace.Equipment)
        {
            _connection.Send(new RepairEquippedItemCommand(character.WorldId, character.Handle,
                (EquipmentSlot)slot));
        }
        else
        {
            _connection.Send(new RepairBagItemCommand(character.WorldId, character.Handle, slot));
        }
    }

    private void OpenSeaTrade(SeaTradeOpenedEvent opened)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (_ownShips.FirstOrDefault(ship => ship.WorldId == opened.ShipId) is not { } ship)
        {
            Log.Warning($"the sea trade of NPC {opened.NpcId} is for ship {opened.ShipId}, which is not an own ship, "
                        + "ignored");

            return;
        }

        CloseNpcDialog();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        _seaTrade.Open(opened, _characterRegistry.Find(opened.NpcId)?.State.Name ?? string.Empty, ship.Name);
        Hud.OpenSeaTrade(_seaTrade, _shipCargo.FindOrAdd(opened.ShipId));
    }

    private void ChangeSeaTradeItem(SeaTradeItemChangedEvent changed)
    {
        if (_seaTrade.Change(changed))
        {
            Hud.RefreshSeaTrade();
        }
    }

    private void ResetSeaTradeItems(SeaTradeItemsResetEvent reset)
    {
        if (_seaTrade.Reset(reset))
        {
            Hud.RefreshSeaTrade();
        }
    }

    private void CloseSeaTradeByDistance()
    {
        if (IsStandingInWorld() && _seaTrade.CloseByDistance(
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition), FindNpcPosition(_seaTrade.NpcId)))
        {
            Hud.CloseSeaTrade();
        }
    }

    private void BuySeaTradeItem(int index, int cargoSlot, int count)
    {
        if (IsStandingInWorld() && _seaTrade.Buy(index, cargoSlot, count) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void SellCargoItem(int cargoSlot, int count)
    {
        if (IsStandingInWorld() && _seaTrade.IsOpen
            && _seaTrade.Sell(cargoSlot, count, _shipCargo.FindOrAdd(_seaTrade.ShipId)) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void OpenBlackMarket(BlackMarketOpenedEvent opened)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        CloseNpcDialog();
        CloseBank();
        CloseBlacksmith();
        CloseCraftByTrigger();
        _blackMarket.Open(opened, _characterRegistry.Find(opened.NpcId)?.State.Name ?? string.Empty);
        Hud.OpenBlackMarket(_blackMarket);
    }

    private void ChangeBlackMarketExchanges(BlackMarketExchangesChangedEvent changed)
    {
        if (_blackMarket.Change(changed))
        {
            Hud.RefreshBlackMarket();
        }
    }

    private void ReceiveBlackMarketItems(BlackMarketExchangedEvent exchanged)
    {
        if (_blackMarket.Receive(exchanged))
        {
            Hud.RefreshBlackMarket();
        }
    }

    private void ReportBlackMarketFailure(BlackMarketExchangeFailedEvent failed)
    {
        if (_blackMarket.IsOpen)
        {
            _systemFeed.Write(new LocalizedText("black-market.failed"));
        }
    }

    private void CloseBlackMarketByDistance()
    {
        if (IsStandingInWorld() && _blackMarket.CloseByDistance(
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition), FindNpcPosition(_blackMarket.NpcId)))
        {
            Hud.CloseBlackMarket();
        }
    }

    private void ExchangeBlackMarketItems(int index)
    {
        if (IsStandingInWorld() && _blackMarket.Exchange(index, _inventory, out _) is { } command)
        {
            _connection.Send(command);
        }
    }

    private void OpenBlacksmith(ForgeOpenedEvent opened)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        var npcId = _npcDialog.NpcId;

        CloseBlacksmithWithoutCancel();
        CloseCraftWithoutUnlock();
        CloseNpcDialog();
        CloseBank();
        _blacksmith.Open(opened.Kind, npcId);
        Hud.OpenBlacksmith(_blacksmith);
    }

    private void PutBlacksmithItem(int slot, int bagSlot)
    {
        if (IsStandingInWorld() && _blacksmith.Put(slot, bagSlot, _inventory, _itemTable))
        {
            Hud.RefreshBlacksmith();
        }
    }

    private void PutBlacksmithItemInFreeSlot(int bagSlot)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (_blacksmith.PutInFreeSlot(bagSlot, _inventory, _itemTable))
        {
            Hud.RefreshBlacksmith();
        }
        else if (_blacksmith is { IsOpen: true, Stage: BlacksmithStage.ChoosingItems }
                 && !_blacksmith.UsedBagSlots.Contains(bagSlot)
                 && _inventory.Bag[bagSlot] is { } instance && _itemTable.TryGetById(instance.ItemId, out var item))
        {
            _systemFeed.Write(new LocalizedText("blacksmith.no-free-slot",
                new Dictionary<string, object> { ["name"] = item.Name }));
        }
    }

    private void TakeBlacksmithItem(int slot)
    {
        if (_blacksmith.Take(slot))
        {
            Hud.RefreshBlacksmith();
        }
    }

    private void SubmitBlacksmith()
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        SendBlacksmithCommands(_blacksmith.Submit(_inventory));

        if (_blacksmith.Stage == BlacksmithStage.ConfirmingCombine)
        {
            Hud.OpenBlacksmithCombineConfirm();
        }
    }

    private void CancelBlacksmithCombine()
    {
        _blacksmith.CancelCombine();
        Hud.RefreshBlacksmith();
    }

    private void ReceiveForgeCost(ForgeCostAskedEvent asked)
    {
        if (IsStandingInWorld() && _blacksmith.ReceiveCost(asked))
        {
            Hud.OpenBlacksmithCostConfirm();

            return;
        }

        _connection.Send(new AnswerForgeCostCommand(false));
    }

    private void AnswerBlacksmithCost(bool isAccepted)
    {
        SendBlacksmithCommands(isAccepted ? _blacksmith.AcceptCost() : _blacksmith.DeclineCost());
    }

    private void TickForging(TimeSpan elapsed)
    {
        if (_blacksmith.Stage == BlacksmithStage.Forging
            && _blacksmith.TickForging(elapsed) is { Count: > 0 } commands)
        {
            SendBlacksmithCommands(commands);
        }
    }

    private void ReceiveForgeRejection(ForgeRejectedEvent rejected)
    {
        if (_blacksmith.ReceiveRejection(rejected))
        {
            Hud.RefreshBlacksmith();
        }
    }

    private void ReceiveForgeResult(ForgeFinishedEvent finished)
    {
        if (IsStandingInWorld() && ForgeKindDefinition.Of(finished.Kind).PlaysResultEffect
                                && finished.Outcome != ForgeOutcome.Unknown
                                && _characterRegistry.Find(finished.CharacterId) is { } character)
        {
            _ = character.PlayEffect(finished.Outcome == ForgeOutcome.Success
                ? ForgeSuccessEffectId
                : ForgeFailureEffectId, Character.NoDummy, loops: null);
        }

        if (_player != null)
        {
            SendBlacksmithCommands(_blacksmith.ReceiveResult(finished, _player.State.WorldId));
        }
    }

    private void CloseBlacksmithByDistance()
    {
        if (IsStandingInWorld() && _blacksmith.IsOpen && FindNpcPosition(_blacksmith.NpcId) is { } npcPosition
            && !NpcDialog.IsInRange(ToContractPoint(_predictedMotion.Character.Motion.MapPosition), npcPosition))
        {
            CloseBlacksmith();
        }
    }

    private void CloseBlacksmith()
    {
        SendBlacksmithCommands(_blacksmith.Close());
    }

    private void CloseBlacksmithWithoutCancel()
    {
        _blacksmith.Close();
        Hud.CloseBlacksmith();
    }

    private void SendBlacksmithCommands(IReadOnlyList<IServerCommand> commands)
    {
        foreach (var command in commands)
        {
            _connection.Send(command);
        }

        if (_blacksmith.IsOpen)
        {
            Hud.RefreshBlacksmith();
        }
        else
        {
            Hud.CloseBlacksmith();
        }
    }

    private void OpenCraft(CraftWindowOpenedEvent opened)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        CloseCraftWithoutUnlock();
        CloseBlacksmithWithoutCancel();
        CloseNpcDialog();
        CloseBank();

        if (!_craft.Open(opened.Skill, _talkedNpcId))
        {
            Log.Warning($"the craft skill {opened.Skill} has no craft window, the character is unlocked");
            _connection.Send(new UnlockCraftCommand());

            return;
        }

        Hud.OpenCraft(_craft);
    }

    private void PutCraftItem(int slot, int bagSlot)
    {
        if (IsStandingInWorld())
        {
            ApplyCraftCheck(_craft.Put(slot, bagSlot, _inventory, _itemTable));
        }
    }

    private void PutCraftItemInFreeSlot(int bagSlot)
    {
        if (IsStandingInWorld())
        {
            ApplyCraftCheck(_craft.PutInFreeSlot(bagSlot, _inventory, _itemTable));
        }
    }

    private void ApplyCraftCheck(CraftSlotCheck check)
    {
        switch (check)
        {
            case CraftSlotCheck.Accepts:
                Hud.RefreshCraft();
                break;
            case CraftSlotCheck.NeedsBlueprint:
                _systemFeed.Announce(new LocalizedText("craft.slot-rejection.blueprint-first"));
                break;
        }
    }

    private void TakeCraftItem(int slot)
    {
        RefreshCraftWhen(_craft.Take(slot));
    }

    private void RefreshCraftWhen(bool isChanged)
    {
        if (isChanged)
        {
            Hud.RefreshCraft();
        }
    }

    private void StartCraft()
    {
        if (IsStandingInWorld())
        {
            SendCraftCommands(_craft.Start());
        }
    }

    private void ReceiveCraftRun(CraftRunStartedEvent started)
    {
        SendCraftCommands(_craft.ReceiveRun(started));
    }

    private void ReceiveCraftRejection(CraftRunRejectedEvent rejected)
    {
        RefreshCraftWhen(_craft.ReceiveRejection(rejected));
    }

    private void ReceiveCraftResult(CraftFinishedEvent finished)
    {
        if (_craft.IsOpen)
        {
            SendCraftCommands(_craft.ReceiveResult(finished, _inventory, _itemTable));
        }
    }

    private void TickCraftRun(TimeSpan elapsed)
    {
        if (_craft.Stage == CraftStage.Running && _craft.TickRun(elapsed) is { Count: > 0 } commands)
        {
            SendCraftCommands(commands);
        }
    }

    private void CloseCraftByDistance()
    {
        if (IsStandingInWorld() && _craft.IsOpen && FindNpcPosition(_craft.NpcId) is { } npcPosition
            && !NpcDialog.IsInRange(ToContractPoint(_predictedMotion.Character.Motion.MapPosition), npcPosition))
        {
            CloseCraftByTrigger();
        }
    }

    private void CloseCraft()
    {
        SendCraftCommands(_craft.Close());
    }

    private void CloseCraftByTrigger()
    {
        SendCraftCommands(_connection.IsOpen ? _craft.CloseByTrigger() : _craft.Discard());
    }

    private void CloseCraftWithoutUnlock()
    {
        SendCraftCommands(_craft.CloseWithoutUnlock());
    }

    private void DiscardCraft()
    {
        SendCraftCommands(_craft.Discard());
    }

    private void SendCraftCommands(IReadOnlyList<IServerCommand> commands)
    {
        foreach (var command in commands)
        {
            _connection.Send(command);
        }

        if (_craft.IsOpen)
        {
            Hud.RefreshCraft();
        }
        else if (Hud.IsCraftOpen)
        {
            Hud.CloseCraft();
        }
    }

    private void CloseNpcDialog()
    {
        _npcDialog.Close();
        Hud.ShowNpcDialog(_npcDialog);
    }

    private void CloseNpcDialogByDistance()
    {
        if (IsStandingInWorld() && _npcDialog.CloseByDistance(
                ToContractPoint(_predictedMotion.Character.Motion.MapPosition),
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
            _talkedNpcId = _npcDialog.NpcId;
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

        if (step.IsTargetOnOtherMap)
        {
            ShowTargetOnOtherMap();
        }

        if (step.WalkTarget is { } walkTarget)
        {
            StartNavigator(ToMapPoint(walkTarget));
        }
    }

    private void FollowQuestLink(MarkupPart? link)
    {
        if (!IsStandingInWorld() || link is not { Point: { } point })
        {
            return;
        }

        if (_linkPlaces.IsOnMap(link, Map.Entry.DisplayName, FindAreaIdAt))
        {
            StartNavigator(ToMapPoint(point));
        }
        else
        {
            ShowTargetOnOtherMap();
        }
    }

    private void ShowTargetOnOtherMap()
    {
        StopWalk();
        Log.Info($"the navigator did not start, because the link target is not on {Map.Entry.DisplayName}");
        _systemFeed.Announce(new LocalizedText("navigation.target-on-other-map"));
    }

    private void StartNavigator(Vector2 target)
    {
        if (!_stateRestrictions!.CanWalk)
        {
            CancelFollow();
            _systemFeed.Announce(new LocalizedText("navigation.walk-stopped"));

            return;
        }

        StandUp();
        StopWalk();

        var position = _predictedMotion!.Character.Motion.MapPosition;

        if (!_navigator!.TryStart(position, target))
        {
            Log.Info($"the navigator found no route from {position} to {target} on {Map.Entry.DisplayName}");
            _systemFeed.Announce(new LocalizedText("navigation.no-route"));

            return;
        }

        PlayerController.MoveTargetMarker.ShowAt(Map.Grid.GroundPointAt(_navigator.Target!.Value),
            hidesWhenWalkEnds: false);
    }

    private void UpdateNavigator(Vector2 position, double delta)
    {
        var isNavigating = _navigator!.Target != null;
        var step = _navigator.Update(position, _predictedMotion!.IsMoving, TimeSpan.FromSeconds(delta));

        if (step.Waypoint is { } waypoint)
        {
            _predictedMotion!.MoveOnCompletePath(waypoint);
        }

        if (step.IsStuck)
        {
            Log.Info($"the navigator stopped, because {_predictedMotion!.Character.State.Name} did not move at "
                     + $"{position}");
            _systemFeed.Announce(new LocalizedText("navigation.stuck"));
        }

        if (isNavigating && _navigator.Target == null)
        {
            PlayerController.MoveTargetMarker.Hide();
        }
    }

    [MemberNotNullWhen(true, nameof(_player), nameof(_predictedMotion), nameof(_navigator), nameof(_followController))]
    private bool CanStartFollow()
    {
        return IsStandingInWorld() && !_predictedMotion.Character.IsDead && !IsSelling(_player);
    }

    private Character? FindFollowTarget(uint targetId)
    {
        return CanStartFollow() && FindInSight(targetId) is { IsDead: false } target
                                && target != _predictedMotion.Character
            ? target
            : null;
    }

    private Character? FindPartyMemberInSight(uint memberId)
    {
        return _characterRegistry.Characters.FirstOrDefault(character =>
            character.IsInsideTree() && character.State.ControlType == CharacterControlType.Player
                                     && character.State.OwnerId == memberId);
    }

    private Character? FindNearbyPartyMember(uint characterId)
    {
        if (_party.Members.FirstOrDefault(member => member.CharacterId == characterId) is not { } member)
        {
            return null;
        }

        var character = FindPartyMemberInSight(characterId);

        if (character == null)
        {
            _systemFeed.Announce(new LocalizedText("follow.not-nearby",
                new Dictionary<string, object> { ["name"] = member.Name }));
        }

        return character;
    }

    private void FollowPartyMember(uint characterId)
    {
        if (CanStartFollow() && FindNearbyPartyMember(characterId) is { } character)
        {
            StartFollow(character.State.WorldId);
        }
    }

    private void CastArmedSkillOnPlayer()
    {
        if (IsStandingInWorld())
        {
            PlayerController.CastArmedSkill(_predictedMotion.Character);
        }
    }

    private void CastArmedSkillOnPartyMember(uint characterId)
    {
        if (IsStandingInWorld() && PlayerAttack.ArmedSkill.Skill != null
                                && FindNearbyPartyMember(characterId) is { } character)
        {
            PlayerController.CastArmedSkill(character);
        }
    }

    private void StartFollow(uint targetId)
    {
        if (!IsStandingInWorld() || FindFollowTarget(targetId) is not { } target)
        {
            return;
        }

        PlayerAttack.StopRepeat();
        PlayerAttack.Stop();
        PlayerController.EndHeldWalk();
        StandUp();
        CancelWalkRequests();

        _followController.Start(targetId, target.State.PlayerName);
        Hud.ShowFollow(target.State.PlayerName);
        FollowRing.ChangeTarget(target);
    }

    private void UpdateFollow(CharacterMotion motion, double delta)
    {
        if (_followController!.TargetId == null)
        {
            return;
        }

        var canWalk = _stateRestrictions!.CanWalk && PlayerAttack.Target == null;
        var step = _followController.Update(motion.MapPosition, motion.IsMoving, canWalk, CreateFollowTarget,
            TimeSpan.FromSeconds(delta));

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion!.MoveOnCompletePathInWindow(walkTarget);
        }

        if (step.StopsWalk)
        {
            _predictedMotion!.Stop();
        }

        if (step.LostName is { } lostName)
        {
            _systemFeed.Announce(new LocalizedText("follow.lost",
                new Dictionary<string, object> { ["name"] = lostName }));
        }

        if (_followController.TargetId is { } targetId)
        {
            FollowRing.ChangeTarget(_characterRegistry.Find(targetId));
        }
        else
        {
            HideFollow();
        }
    }

    private void EndFollow()
    {
        if (_followController?.TargetId == null)
        {
            return;
        }

        CancelWalkRequests();

        if (!_predictedMotion!.IsAttacking)
        {
            _predictedMotion.Stop();
        }
    }

    private void CancelFollow()
    {
        _followController?.Cancel();
        HideFollow();
    }

    private void HideFollow()
    {
        Hud.HideFollow();
        FollowRing.ChangeTarget(null);
    }

    private FollowTarget? CreateFollowTarget(uint targetId)
    {
        return _characterRegistry.Find(targetId) is { } target
               && _characterRegistry.FindServerMotion(targetId) is { } motion
            ? new FollowTarget(motion.Position, motion.Velocity, target.IsDead)
            : null;
    }

    private void StopWalk()
    {
        CancelWalkRequests();
        _predictedMotion!.Stop();
    }

    private void StopNavigator()
    {
        if (_navigator?.Target == null)
        {
            return;
        }

        _navigator.Stop();
        PlayerController.MoveTargetMarker.Hide();
    }

    private void RunNpcDialogRequestStep(NpcDialogRequestStep step)
    {
        if (!IsStandingInWorld())
        {
            return;
        }

        if (step.Request is { } request)
        {
            _talkedNpcId = request.NpcId;
            _connection.Send(request);
        }

        if (step.FaceTarget is { } faceTarget)
        {
            _predictedMotion.Character.Motion.FaceToward(ToMapPoint(faceTarget));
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

    private System.Numerics.Vector2? FindPlayerPosition(uint playerId)
    {
        return _characterRegistry.Find(playerId) is { } player ? ToContractPoint(player.Motion.MapPosition) : null;
    }

    private void RunTradeRequestStep(TradeRequestStep step)
    {
        if (!IsStandingInWorld() || _tradeSession.IsOpen)
        {
            return;
        }

        if (step.Request is { } request)
        {
            _connection.Send(request);
        }

        if (step.WalkTarget is { } walkTarget)
        {
            _predictedMotion.MoveTo(ToMapPoint(walkTarget));
        }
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

    [MemberNotNullWhen(true, nameof(_player), nameof(_predictedMotion), nameof(_navigator), nameof(_followController))]
    private bool IsStandingInWorld()
    {
        return _player != null && _predictedMotion != null && _navigator != null && _followController != null;
    }

    private void UpdateHudVisibility()
    {
        Hud.Visible = IsStandingInWorld() && !LoadingScreen.Visible;
    }

    private bool IsOwnCharacter(uint worldId)
    {
        return worldId == _player!.State.WorldId;
    }

    private bool IsMainCharacter(uint worldId)
    {
        return worldId == _predictedMotion!.Character.State.WorldId;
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
        else if (Hud.IsFightInviteOpen)
        {
            Hud.DeclineFightInvite();
        }
        else if (_tradeSession.IsOpen)
        {
            CancelTrade();
        }
        else if (Hud.IsStallViewOpen)
        {
            CloseStallView();
        }
        else if (Hud.IsStallSetupOpen && !_stallSetup.IsOpen)
        {
            CloseStall();
        }
        else if (Hud.IsRepairing)
        {
            Hud.EndRepair();
        }
        else if (Hud.IsBlacksmithOpen)
        {
            CloseBlacksmith();
        }
        else if (Hud.IsCraftOpen)
        {
            CloseCraft();
        }
        else if (Hud.IsBankOpen)
        {
            CloseBank();
        }
        else if (Hud.IsNpcShopTradeBoxOpen)
        {
            Hud.CloseNpcShopTradeBox();
        }
        else if (Hud.IsNpcShopOpen)
        {
            Hud.CloseNpcShop();
        }
        else if (Hud.IsSeaTradeOpen)
        {
            Hud.CloseSeaTrade();
        }
        else if (Hud.IsBlackMarketConfirming)
        {
            Hud.CancelBlackMarketConfirm();
        }
        else if (Hud.IsBlackMarketOpen)
        {
            Hud.CloseBlackMarket();
        }
        else if (Hud.IsNpcDialogOpen && _npcDialog.QuestPage != null)
        {
            BackFromQuestPage();
        }
        else if (Hud.IsNpcDialogOpen)
        {
            CloseNpcDialog();
        }
        else if (Hud.IsMapOpen)
        {
            Hud.CloseMap();
        }
        else if (Hud.IsNpcListOpen)
        {
            Hud.CloseNpcList();
        }
        else if (Hud.IsMonsterInfoOpen)
        {
            Hud.CloseMonsterInfo();
        }
        else if (Hud.IsLaunchListOpen)
        {
            Hud.CloseLaunchList();
        }
        else if (Hud.IsShipBuildOpen)
        {
            Hud.CancelShipBuild();
        }
        else if (Hud.IsGuildWindowOpen)
        {
            Hud.CloseGuildWindow();
        }
        else if (Hud.IsGuildListOpen)
        {
            Hud.CloseGuildList();
        }
        else if (Hud.IsGuildWarOpen)
        {
            Hud.CloseGuildWar();
        }
        else if (Hud.IsQuestWindowOpen)
        {
            Hud.CloseQuestWindow();
        }
        else if (Hud.IsSkillWindowOpen)
        {
            Hud.CloseSkillWindow();
        }
        else if (Hud.IsCharacterInfoOpen)
        {
            Hud.CloseCharacterInfoWindow();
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
        _audio.StopMusic();
        _skillBag.Clear();
        ClearSkillStates();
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
        if (_player != null && IsSelling(_player))
        {
            GameMenu.Dismiss();
            _systemFeed.Announce(new LocalizedText("stall.switch-character"));

            return;
        }

        _audio.StopMusic();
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

        CancelWalkRequests();
        PlayerController.Release();
        PlayerAttack.Release();
        Map.Clear();
        _skillBag.Clear();
        ClearSkillStates();

        _connection.Send(new EndPlayCommand());
    }

    private void ClearSkillStates()
    {
        _stateListQueue.Clear();
        _areaStateLook?.StopAll();

        foreach (var character in _characterRegistry?.Characters ?? [])
        {
            character.SkillStates.Clear();
        }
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

    private enum AttributeChangeSource
    {
        InitialSync,
        Sync,
        Skill,
    }
}
