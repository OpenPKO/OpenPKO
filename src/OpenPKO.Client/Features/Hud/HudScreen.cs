using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Info;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Features.Maps;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Bank;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.SeaTrade;
using OpenPKO.Client.Features.BlackMarket;
using OpenPKO.Client.Features.Blacksmith;
using OpenPKO.Client.Features.Craft;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Features.Repair;
using OpenPKO.Client.Features.Respawn;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Ships.Data;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.Rendering.Effects;
using OpenPKO.Client.Rendering.Models;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Cursors;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Content;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Quests;
using OpenPKO.Contracts.Tables.Rigs;
using OpenPKO.Contracts.Tables.Ships;
using OpenPKO.Contracts.Tables.Skills;
using OpenPKO.Contracts.Tables.World;
using OpenPKO.Logging;

namespace OpenPKO.Client.Features.Hud;

public partial class HudScreen : Screen
{
    public static readonly StringName GuildWindowAction = "guild_window";

    private const float StackSeparation = 16f;

    private const float FairyFrameMarginBottom = 4f;

    private const float NpcShopGap = 8f;

    private const float BroadcastBoxGap = 8f;

    private readonly Dictionary<uint, PartyFrame> _partyFrames = [];

    private readonly List<InviteCard> _inviteCards = [];

    private readonly List<QuestCard> _questCards = [];

    private readonly HashSet<int> _collapsedQuestIds = [];

    private readonly Dictionary<StringName, WindowFrame> _windowsByAction = [];

    private JobTable _jobTable = null!;

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private Localizer _localizer = null!;

    private SystemFeed _systemFeed = null!;

    private QuestLog? _questLog;

    private QuestPins? _questPins;

    private NpcShopSession? _npcShop;

    private BankSession? _bank;

    private Vault? _vault;

    private SeaTradeSession? _seaTrade;

    private ShipCargo? _seaTradeCargo;

    private BlackMarketSession? _blackMarket;

    private BlacksmithSession? _blacksmith;

    private CraftSession? _craft;

    private TradeSession? _trade;

    private StallSetup? _stallSetup;

    private StallView? _stallView;

    private CharacterInventory? _inventory;
    private WorldCursorService _worldCursorService = null!;
    private readonly RepairState _repair = new();
    private bool _isRepairAnswerPending;
    private bool _isGuildApplicationConfirmPending;

    private CharacterState? _player;

    private TextureCache _textureCache = null!;

    private SkillStateList? _mainCharacterStates;

    private StateIconOrder _stateIconOrder = new();

    private float _zoneBannerDefaultY;


    [Signal] public delegate void InviteAcceptedEventHandler(InviteKind kind, uint inviterId);

    [Signal] public delegate void InviteDeclinedEventHandler(InviteKind kind, uint inviterId);

    [Signal] public delegate void BagLockRequestedEventHandler();

    [Signal] public delegate void BagUnlockRequestedEventHandler(string code);

    [Signal] public delegate void BagItemMoveRequestedEventHandler(int source, int destination);

    [Signal] public delegate void BagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void BagSortRequestedEventHandler(int key);

    [Signal] public delegate void BagItemUseRequestedEventHandler(int source);

    [Signal] public delegate void BagItemEquipRequestedEventHandler(int source);

    [Signal] public delegate void BagItemEquipToSlotRequestedEventHandler(int source, int slot);

    [Signal] public delegate void ItemUnequipRequestedEventHandler(int slot, int destination);

    [Signal] public delegate void TemporaryBagItemTakeRequestedEventHandler(int source, int destination);

    [Signal] public delegate void TemporaryBagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void TemporaryBagTakeAllRequestedEventHandler();

    [Signal] public delegate void BagItemDeleteRequestedEventHandler(int source);

    [Signal] public delegate void BagItemThrowRequestedEventHandler(int source, int count);

    [Signal] public delegate void BlacksmithCloseRequestedEventHandler();

    [Signal] public delegate void BlacksmithSlotDroppedEventHandler(int slot, int bagSlot);

    [Signal] public delegate void BlacksmithSlotTakeRequestedEventHandler(int slot);

    [Signal] public delegate void BlacksmithBagItemPutRequestedEventHandler(int bagSlot);

    [Signal] public delegate void BlacksmithActionRequestedEventHandler();

    [Signal] public delegate void BlacksmithCombineConfirmedEventHandler();

    [Signal] public delegate void BlacksmithCombineCancelledEventHandler();

    [Signal] public delegate void BlacksmithCostAnsweredEventHandler(bool isAccepted);

    [Signal] public delegate void CraftCloseRequestedEventHandler();

    [Signal] public delegate void CraftSlotDroppedEventHandler(int slot, int bagSlot);

    [Signal] public delegate void CraftSlotTakeRequestedEventHandler(int slot);

    [Signal] public delegate void CraftBagItemPutRequestedEventHandler(int bagSlot);

    [Signal] public delegate void CraftStartRequestedEventHandler();

    [Signal] public delegate void CraftStopRequestedEventHandler();

    [Signal] public delegate void CraftBetRequestedEventHandler(bool isBig);

    [Signal] public delegate void CraftRunAddedEventHandler();

    [Signal] public delegate void CraftRunRemovedEventHandler();

    [Signal] public delegate void TradeCancelRequestedEventHandler();

    [Signal] public delegate void TradeItemPutRequestedEventHandler(int tradeSlot, int bagSlot, int count);

    [Signal] public delegate void TradeItemTakeRequestedEventHandler(int tradeSlot);

    [Signal] public delegate void TradeGoldSetRequestedEventHandler(long gold);

    [Signal] public delegate void TradeLockRequestedEventHandler();

    [Signal] public delegate void TradeConfirmRequestedEventHandler();

    [Signal] public delegate void StallSetUpRequestedEventHandler(string name);

    [Signal] public delegate void StallOfflineModeRequestedEventHandler();

    [Signal] public delegate void StallItemPutRequestedEventHandler(int slot, int bagSlot, int count, long price);

    [Signal] public delegate void StallItemTakeRequestedEventHandler(int slot);

    [Signal] public delegate void StallCloseRequestedEventHandler();

    [Signal] public delegate void StallViewCloseRequestedEventHandler();

    [Signal] public delegate void StallBuyRequestedEventHandler(int slot, int count, int bagSlot);

    [Signal] public delegate void StallViewRequestedEventHandler(uint sellerId);

    [Signal] public delegate void NpcShopBuyRequestedEventHandler(int shopItemIndex, int bagSlot, int count);

    [Signal] public delegate void NpcShopSellRequestedEventHandler(int bagSlot, int count);

    [Signal] public delegate void BankCloseRequestedEventHandler();

    [Signal] public delegate void BankDepositRequestedEventHandler(int bagSlot, int count, int slot);

    [Signal] public delegate void BankWithdrawalRequestedEventHandler(int slot, int count, int bagSlot);

    [Signal] public delegate void BankRearrangeRequestedEventHandler(int source, int destination);

    [Signal] public delegate void SeaTradeBuyRequestedEventHandler(int index, int cargoSlot, int count);

    [Signal] public delegate void SeaTradeSellRequestedEventHandler(int cargoSlot, int count);

    [Signal] public delegate void BlackMarketExchangeRequestedEventHandler(int index);

    [Signal] public delegate void NpcDialogCloseRequestedEventHandler();

    [Signal] public delegate void NpcDialogOptionSelectedEventHandler(int index);

    [Signal] public delegate void NpcDialogFocusMoveRequestedEventHandler(int step);

    [Signal] public delegate void NpcDialogFocusedRowSelectRequestedEventHandler();

    [Signal] public delegate void NpcDialogLinkClickedEventHandler(int partIndex);

    [Signal] public delegate void NpcDialogObjectiveLinkClickedEventHandler(int objectiveIndex, int partIndex);

    [Signal] public delegate void NpcDialogQuestSelectedEventHandler(int index);

    [Signal] public delegate void NpcDialogRewardSelectedEventHandler(int index);

    [Signal] public delegate void NpcDialogBackRequestedEventHandler();

    [Signal] public delegate void NpcDialogQuestPageConfirmedEventHandler();

    [Signal] public delegate void QuestSelectedEventHandler(int questId);

    [Signal] public delegate void QuestAbandonConfirmedEventHandler(int questId);

    [Signal] public delegate void QuestPinToggledEventHandler(int questId);

    [Signal] public delegate void QuestAutoPinToggledEventHandler(bool isOn);

    [Signal] public delegate void QuestLinkClickedEventHandler(int partIndex);

    [Signal] public delegate void QuestObjectiveLinkClickedEventHandler(int questId, int objectiveIndex, int partIndex);

    [Signal] public delegate void TownRespawnRequestedEventHandler();

    [Signal] public delegate void ReviveOfferAnsweredEventHandler(bool isAccepted);

    [Signal] public delegate void DockShipSelectedEventHandler(uint npcId, int listType, int shipIndex);

    [Signal] public delegate void DockListCancelledEventHandler(uint npcId);

    [Signal] public delegate void ShipInfoRequestedEventHandler();

    [Signal] public delegate void ShipBuildPartStepRequestedEventHandler(int slot, int direction);

    [Signal] public delegate void ShipBuildRequestedEventHandler(string name);

    [Signal] public delegate void ShipBuildCancelledEventHandler();

    [Signal] public delegate void CargoItemMoveRequestedEventHandler(int source, int destination);

    [Signal] public delegate void SkillUpgradeRequestedEventHandler(int skillId);

    [Signal] public delegate void StatPointSpendRequestedEventHandler(CharacterStat stat);

    [Signal] public delegate void LootFilterChangedEventHandler(int itemId, bool isShown);

    [Signal] public delegate void SkillUseRequestedEventHandler(int skillId);

    [Signal] public delegate void CargoItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void CargoItemThrowRequestedEventHandler(int source, int count);

    [Signal] public delegate void MapClickedEventHandler(Vector2 mapPoint);

    [Signal] public delegate void ItemRepairRequestedEventHandler(ItemPlace place, int slot);

    [Signal] public delegate void ItemRepairAnsweredEventHandler(bool isAccepted);

    [Signal] public delegate void MonsterInfoRequestedEventHandler(int monsterId);

    [Signal] public delegate void FightRequestedEventHandler(FightKind kind, uint targetId, int targetHandle);

    [Signal] public delegate void PartyInviteRequestedEventHandler(string targetName);

    [Signal] public delegate void TradeRequestedEventHandler(uint targetId);

    [Signal] public delegate void PartyLeaveRequestedEventHandler();

    [Signal] public delegate void PartyKickRequestedEventHandler(uint memberId);

    [Signal] public delegate void OwnMenuRequestedEventHandler(Vector2 position);

    [Signal] public delegate void PartyMemberMenuRequestedEventHandler(uint characterId, Vector2 position);

    [Signal] public delegate void PartyMemberFollowRequestedEventHandler(uint characterId);

    [Signal] public delegate void PlayerFrameClickedEventHandler();

    [Signal] public delegate void PartyFrameClickedEventHandler(uint characterId);

    [Signal] public delegate void FollowRequestedEventHandler(uint targetId);

    [Signal] public delegate void ChatNameMenuRequestedEventHandler(string playerName, Vector2 position);

    [Signal] public delegate void GuildMemberMenuRequestedEventHandler(string memberName, Vector2 position);

    [Signal] public delegate void GuildCreateRequestedEventHandler(string guildName, string password);

    [Signal] public delegate void GuildCreateCancelledEventHandler();

    [Signal] public delegate void GuildApplyRequestedEventHandler(int guildId);

    [Signal] public delegate void GuildApplicationConfirmedEventHandler();

    [Signal] public delegate void GuildApplicationCancelledEventHandler();

    [Signal] public delegate void GuildApproveRequestedEventHandler(uint characterId);

    [Signal] public delegate void GuildRejectRequestedEventHandler(uint characterId);

    [Signal] public delegate void GuildKickRequestedEventHandler(uint characterId);

    [Signal] public delegate void GuildPermissionChangeRequestedEventHandler(uint characterId, GuildPermissions permission);

    [Signal] public delegate void GuildMottoChangeRequestedEventHandler(string motto);

    [Signal] public delegate void GuildLeaveRequestedEventHandler();

    [Signal] public delegate void GuildDisbandRequestedEventHandler(string password);

    [Signal] public delegate void VaultRequestedEventHandler();

    [Signal] public delegate void VaultLogRequestedEventHandler();

    [Signal] public delegate void VaultLogPreviousPageRequestedEventHandler();

    [Signal] public delegate void VaultLogNextPageRequestedEventHandler();

    [Signal] public delegate void VaultDepositRequestedEventHandler(int bagSlot, int count, int slot);

    [Signal] public delegate void VaultWithdrawalRequestedEventHandler(int slot, int count, int bagSlot);

    [Signal] public delegate void VaultRearrangeRequestedEventHandler(int source, int destination);

    [Signal] public delegate void VaultGoldDepositRequestedEventHandler(int gold);

    [Signal] public delegate void VaultGoldWithdrawalRequestedEventHandler(int gold);

    [Signal] public delegate void GuildWarBidRequestedEventHandler(int rank, int bid);

    [Signal] public delegate void FightInviteAnsweredEventHandler(bool isAccepted);

    [Signal] public delegate void ChatSendRequestedEventHandler(ChatChannel channel, string text);

    [Signal] public delegate void ChatPrivateMessageSendRequestedEventHandler(string targetName, string text);

    [Signal] public delegate void WindowToggleRequestedEventHandler(StringName action);

    [Signal] public delegate void GameMenuRequestedEventHandler();

    [Export] public PlayerFrame PlayerFrame { get; set; } = null!;

    [Export] public ShipFrame ShipFrame { get; set; } = null!;

    [Export] public FairyFrame FairyFrame { get; set; } = null!;

    [Export] public Control Stack { get; set; } = null!;

    [Export] public Control PartyBlock { get; set; } = null!;

    [Export] public Container PartyFrames { get; set; } = null!;

    [Export] public PackedScene PartyFrameScene { get; set; } = null!;

    [Export] public Container InviteCards { get; set; } = null!;

    [Export] public PackedScene InviteCardScene { get; set; } = null!;

    [Export] public InventoryWindow InventoryWindow { get; set; } = null!;

    [Export] public NpcDialogWindow NpcDialogWindow { get; set; } = null!;

    [Export] public QuestWindow QuestWindow { get; set; } = null!;

    [Export] public Container QuestCards { get; set; } = null!;

    [Export] public PackedScene QuestCardScene { get; set; } = null!;

    [Export] public ZoneBanner ZoneBanner { get; set; } = null!;

    [Export] public ScreenText ScreenText { get; set; } = null!;

    [Export] public Minimap Minimap { get; set; } = null!;

    [Export] public MapWindow MapWindow { get; set; } = null!;

    [Export] public NpcListWindow NpcListWindow { get; set; } = null!;

    [Export] public MonsterInfoWindow MonsterInfoWindow { get; set; } = null!;

    [Export] public DeathWindow DeathWindow { get; set; } = null!;

    [Export] public LaunchListWindow LaunchListWindow { get; set; } = null!;

    [Export] public ShipInfoWindow ShipInfoWindow { get; set; } = null!;

    [Export] public ShipBuildWindow ShipBuildWindow { get; set; } = null!;

    [Export] public SkillWindow SkillWindow { get; set; } = null!;

    [Export] public CharacterInfoWindow CharacterInfoWindow { get; set; } = null!;

    [Export] public GuildWindow GuildWindow { get; set; } = null!;

    [Export] public GuildCreateWindow GuildCreateWindow { get; set; } = null!;

    [Export] public GuildListWindow GuildListWindow { get; set; } = null!;

    [Export] public ConfirmPopup GuildApplicationConfirmPopup { get; set; } = null!;

    [Export] public GuildWarWindow GuildWarWindow { get; set; } = null!;

    [Export] public HotbarView HotbarView { get; set; } = null!;

    [Export] public WindowBar WindowBar { get; set; } = null!;

    [Export] public StateIconRow HelpfulStateIcons { get; set; } = null!;

    [Export] public StateIconRow HarmfulStateIcons { get; set; } = null!;

    [Export] public Label FollowLabel { get; set; } = null!;

    [Export] public BossPanel BossPanel { get; set; } = null!;

    [Export] public NpcShopWindow NpcShopWindow { get; set; } = null!;

    [Export] public NpcShopTradeBox NpcShopTradeBox { get; set; } = null!;

    [Export] public BankWindow BankWindow { get; set; } = null!;

    [Export] public SeaTradeWindow SeaTradeWindow { get; set; } = null!;

    [Export] public BlackMarketWindow BlackMarketWindow { get; set; } = null!;

    [Export] public BlacksmithWindow BlacksmithWindow { get; set; } = null!;

    [Export] public CraftWindow CraftWindow { get; set; } = null!;

    [Export] public TradeWindow TradeWindow { get; set; } = null!;

    [Export] public StallSetupWindow StallSetupWindow { get; set; } = null!;

    [Export] public StallWindow StallWindow { get; set; } = null!;

    [Export] public PlayerMenu PlayerMenu { get; set; } = null!;

    [Export] public FightInviteWindow FightInviteWindow { get; set; } = null!;

    [Export] public RepairConfirmPopup RepairConfirmPopup { get; set; } = null!;

    [Export] public ChatPanel ChatPanel { get; set; } = null!;

    [Export] public ScrollLine ScrollLine { get; set; } = null!;

    [Export] public BroadcastBox BroadcastBox { get; set; } = null!;

    [Export] public NoticePopup NoticePopup { get; set; } = null!;

    public uint? PlayerMenuTargetId => PlayerMenu.TargetId;

    public bool IsFightInviteOpen => FightInviteWindow.Visible;

    public bool IsNpcShopOpen => NpcShopWindow.IsOpen;

    public bool IsBankOpen => BankWindow.IsOpen;

    public bool IsNpcShopTradeBoxOpen => NpcShopTradeBox.IsOpen;

    public bool IsSeaTradeOpen => SeaTradeWindow.IsOpen;

    public bool IsBlackMarketOpen => BlackMarketWindow.IsOpen;

    public bool IsBlackMarketConfirming => BlackMarketWindow.IsConfirming;

    public bool IsBlacksmithOpen => BlacksmithWindow.IsOpen;

    public bool IsCraftOpen => CraftWindow.IsOpen;

    public bool IsTradeOpen => TradeWindow.IsOpen;

    public bool IsStallSetupOpen => StallSetupWindow.IsOpen;

    public bool IsStallViewOpen => StallWindow.IsOpen;

    public bool IsInventoryOpen => InventoryWindow.Visible;

    public bool IsRepairing => _repair.IsActive;

    public bool IsNpcDialogOpen => NpcDialogWindow.Visible;

    public bool IsQuestWindowOpen => QuestWindow.Visible;

    public bool IsLaunchListOpen => LaunchListWindow.IsOpen;

    public bool IsShipInfoOpen => ShipInfoWindow.IsOpen;

    public bool IsShipBuildOpen => ShipBuildWindow.IsOpen;

    public bool IsMapOpen => MapWindow.Visible;

    public bool IsNpcListOpen => NpcListWindow.Visible;

    public bool IsMonsterInfoOpen => MonsterInfoWindow.Visible;

    public bool IsSkillWindowOpen => SkillWindow.Visible;

    public bool IsCharacterInfoOpen => CharacterInfoWindow.Visible;

    public bool IsGuildWindowOpen => GuildWindow.Visible;

    public bool IsGuildListOpen => GuildListWindow.Visible;

    public bool IsGuildWarOpen => GuildWarWindow.Visible;

    private IReadOnlyList<Control> WindowsForBagItems =>
    [
        BankWindow, NpcShopWindow, TradeWindow, StallSetupWindow, StallWindow, BlacksmithWindow, CraftWindow,
        SeaTradeWindow, BlackMarketWindow,
    ];

    public void Setup(JobTable jobs, ItemTable items, GemTable gems, ItemTooltipMapper itemTooltipMapper,
        TextureCache textures, CharacterTable characters, ModelFactory modelFactory, RigTable rigs, QuestTable quests,
        ShipTable ships, ShipPartTable shipParts, SkillTable skills, SkillBag skillBag, Hotbar hotbar,
        Localizer localizer, ClientSettings settings, WorldCursorService worldCursorService, ChatLog chat,
        SystemFeed systemFeed, EmoticonSet emoticons, BlockList blockList, RefineEffectTable refineEffects,
        EffectLibrary effectLibrary, TableReader tableReader)
    {
        _worldCursorService = worldCursorService;
        _jobTable = jobs;
        _characterTable = characters;
        _modelFactory = modelFactory;
        _rigTable = rigs;
        _itemTable = items;
        _localizer = localizer;
        _systemFeed = systemFeed;
        _textureCache = textures;

        PlayerFrame.Setup(characters, modelFactory, rigs, items, localizer);
        ShipFrame.Setup(characters, modelFactory, rigs, ships, shipParts, localizer);
        FairyFrame.Setup(items, itemTooltipMapper, textures, localizer);
        InventoryWindow.Setup(items, skills, skillBag, itemTooltipMapper, textures, localizer, characters, modelFactory,
            rigs, effectLibrary, tableReader, refineEffects, gems);
        NpcShopWindow.Setup(items, itemTooltipMapper, textures, localizer);
        NpcShopTradeBox.Setup(localizer);
        BankWindow.Setup(items, itemTooltipMapper, textures, localizer);
        RepairConfirmPopup.Setup(localizer);
        SeaTradeWindow.Setup(items, itemTooltipMapper, textures, localizer);
        BlackMarketWindow.Setup(items, itemTooltipMapper, textures, localizer);
        BlacksmithWindow.Setup(items, gems, itemTooltipMapper, textures, localizer);
        CraftWindow.Setup(items, itemTooltipMapper, textures, localizer);
        TradeWindow.Setup(items, itemTooltipMapper, textures, localizer);
        StallSetupWindow.Setup(items, itemTooltipMapper, textures, localizer);
        StallWindow.Setup(items, itemTooltipMapper, textures, localizer);
        NpcDialogWindow.Setup(localizer, items, characters, itemTooltipMapper, textures);
        QuestWindow.Setup(localizer, items, characters, itemTooltipMapper, textures, quests);
        MapWindow.Setup(localizer, settings);
        NpcListWindow.Setup(localizer);
        MonsterInfoWindow.Setup(localizer, items, itemTooltipMapper, textures, settings.FilteredItemIds);
        FightInviteWindow.Setup(localizer);
        ZoneBanner.Setup(localizer);
        DeathWindow.Setup(localizer);
        LaunchListWindow.Setup(characters, modelFactory, rigs, ships, shipParts, items, textures, localizer);
        ShipInfoWindow.Setup(characters, modelFactory, rigs, ships, shipParts, items, itemTooltipMapper, textures,
            localizer);
        ShipBuildWindow.Setup(characters, modelFactory, rigs, ships, shipParts, localizer);
        BossPanel.Setup(localizer);
        SkillWindow.Setup(skills, skillBag, textures, localizer);
        CharacterInfoWindow.Setup(jobs, localizer);
        GuildWindow.Setup(items, itemTooltipMapper, textures, localizer);
        GuildCreateWindow.Setup(localizer);
        GuildWarWindow.Setup(localizer);
        HotbarView.Setup(hotbar, skills, itemTooltipMapper, textures, localizer);
        HelpfulStateIcons.Setup(textures, localizer);
        HarmfulStateIcons.Setup(textures, localizer);
        ChatPanel.Setup(localizer, chat, systemFeed, settings, emoticons);
        PlayerMenu.Setup(blockList);
        BroadcastBox.Setup(emoticons);
        ScrollLine.Setup(emoticons);
        WindowBar.Setup(localizer, new ActionKeyText(localizer));
    }

    public override void _Ready()
    {
        InventoryWindow.BagLockRequested += () => EmitSignal(SignalName.BagLockRequested);
        InventoryWindow.BagUnlockRequested += code => EmitSignal(SignalName.BagUnlockRequested, code);
        InventoryWindow.UnlockCodeRejected += error => _systemFeed.Announce(error);
        InventoryWindow.BagItemMoveRequested += (source, destination) =>
            EmitSignal(SignalName.BagItemMoveRequested, source, destination);
        InventoryWindow.BagItemSplitRequested += (source, count, destination) =>
            EmitSignal(SignalName.BagItemSplitRequested, source, count, destination);
        InventoryWindow.BagSortRequested += key => EmitSignal(SignalName.BagSortRequested, key);
        InventoryWindow.BagItemUseRequested += source => EmitSignal(SignalName.BagItemUseRequested, source);
        InventoryWindow.BagItemEquipRequested += source => EmitSignal(SignalName.BagItemEquipRequested, source);
        InventoryWindow.BagItemEquipToSlotRequested += (source, slot) =>
            EmitSignal(SignalName.BagItemEquipToSlotRequested, source, slot);
        InventoryWindow.ItemUnequipRequested += (slot, destination) =>
            EmitSignal(SignalName.ItemUnequipRequested, slot, destination);
        InventoryWindow.TemporaryBagItemTakeRequested += (source, destination) =>
            EmitSignal(SignalName.TemporaryBagItemTakeRequested, source, destination);
        InventoryWindow.TemporaryBagItemSplitRequested += (source, count, destination) =>
            EmitSignal(SignalName.TemporaryBagItemSplitRequested, source, count, destination);
        InventoryWindow.TemporaryBagTakeAllRequested += () => EmitSignal(SignalName.TemporaryBagTakeAllRequested);
        InventoryWindow.BagItemDeleteRequested += source => EmitSignal(SignalName.BagItemDeleteRequested, source);
        InventoryWindow.BagItemThrowRequested += (source, count) =>
            EmitSignal(SignalName.BagItemThrowRequested, source, count);
        InventoryWindow.BagItemSellRequested += (source, cell) => OpenSale(source, cell);
        InventoryWindow.BagItemQuickSellRequested += SellStack;
        InventoryWindow.ItemRepairRequested += RequestItemRepair;
        InventoryWindow.VisibilityChanged += DeclineRepairOnBagClose;
        RepairConfirmPopup.Confirmed += () => AnswerRepair(true);
        RepairConfirmPopup.Closed += () => AnswerRepair(false);
        InventoryWindow.ShopItemDropped += (shopItemIndex, destination, cell) =>
            OpenBuy(shopItemIndex, destination, cell);
        InventoryWindow.VisibilityChanged += RequestBankCloseOnBagClose;
        InventoryWindow.BankItemDropped += (slot, bagSlot) => BankWindow.StorageGrid.DropOnBag(slot, bagSlot);
        InventoryWindow.BagItemBankDepositRequested += bagSlot => BankWindow.StorageGrid.AskToDeposit(bagSlot);
        InventoryWindow.BagItemBankQuickDepositRequested += bagSlot => BankWindow.StorageGrid.QuickDeposit(bagSlot);
        InventoryWindow.VaultAccess = FindVaultTarget;
        InventoryWindow.VaultItemDropped += (slot, bagSlot) =>
            GuildWindow.VaultView.StorageGrid.DropOnBag(slot, bagSlot);
        InventoryWindow.BagItemVaultDepositRequested += bagSlot =>
            GuildWindow.VaultView.StorageGrid.AskToDeposit(bagSlot, () => FindVaultTarget() != null);
        InventoryWindow.BagItemVaultQuickDepositRequested += bagSlot =>
            GuildWindow.VaultView.StorageGrid.QuickDeposit(bagSlot);

        foreach (var window in WindowsForBagItems)
        {
            window.VisibilityChanged += RefreshVault;
        }

        BankWindow.CloseRequested += () => EmitSignal(SignalName.BankCloseRequested);
        BankWindow.StorageGrid.DepositRequested += (bagSlot, count, slot) =>
            EmitSignal(SignalName.BankDepositRequested, bagSlot, count, slot);
        BankWindow.StorageGrid.WithdrawalRequested += (slot, count, bagSlot) =>
            EmitSignal(SignalName.BankWithdrawalRequested, slot, count, bagSlot);
        BankWindow.StorageGrid.RearrangeRequested += (source, destination) =>
            EmitSignal(SignalName.BankRearrangeRequested, source, destination);
        NpcShopWindow.CloseRequested += CloseNpcShop;
        NpcShopWindow.PageSelected += SelectNpcShopPage;
        NpcShopWindow.ShopItemClicked += (index, cell) => OpenBuy(index, null, cell);
        NpcShopWindow.ShopItemQuickBuyRequested += BuyOne;
        NpcShopWindow.BagItemDropped += (bagSlot, anchor) => OpenSale(bagSlot, anchor);
        NpcShopTradeBox.BuyConfirmed += (shopItemIndex, bagSlot, count) => EmitSignal(SeaTradeWindow.IsOpen
            ? SignalName.SeaTradeBuyRequested
            : SignalName.NpcShopBuyRequested, shopItemIndex, bagSlot, count);
        NpcShopTradeBox.SaleConfirmed += (bagSlot, count) => EmitSignal(SeaTradeWindow.IsOpen
            ? SignalName.SeaTradeSellRequested
            : SignalName.NpcShopSellRequested, bagSlot, count);
        SeaTradeWindow.CloseRequested += CloseSeaTrade;
        SeaTradeWindow.ItemDropped += (index, cargoSlot, anchor) =>
            OpenSeaTradeBuy(index, cargoSlot >= 0 ? cargoSlot : null, anchor);
        SeaTradeWindow.ItemQuickBuyRequested += BuyOneSeaTradeItem;
        SeaTradeWindow.CargoItemSaleRequested += OpenCargoSale;
        BlackMarketWindow.CloseRequested += CloseBlackMarket;
        BlackMarketWindow.ExchangeRequested += RequestBlackMarketExchange;
        BlackMarketWindow.ExchangeConfirmed += index =>
            EmitSignal(SignalName.BlackMarketExchangeRequested, index);
        BlacksmithWindow.CloseRequested += () => EmitSignal(SignalName.BlacksmithCloseRequested);
        BlacksmithWindow.SlotDropped += (slot, bagSlot) => EmitSignal(SignalName.BlacksmithSlotDropped, slot, bagSlot);
        BlacksmithWindow.SlotTakeRequested += slot => EmitSignal(SignalName.BlacksmithSlotTakeRequested, slot);
        BlacksmithWindow.SlotRejected += text => _systemFeed.Write(text);
        BlacksmithWindow.ActionRequested += () => EmitSignal(SignalName.BlacksmithActionRequested);
        BlacksmithWindow.CombineConfirmed += () => EmitSignal(SignalName.BlacksmithCombineConfirmed);
        BlacksmithWindow.CombineCancelled += () => EmitSignal(SignalName.BlacksmithCombineCancelled);
        BlacksmithWindow.CostAnswered += isAccepted => EmitSignal(SignalName.BlacksmithCostAnswered, isAccepted);
        InventoryWindow.BlacksmithPutRequested += bagSlot =>
            EmitSignal(SignalName.BlacksmithBagItemPutRequested, bagSlot);
        CraftWindow.CloseRequested += () => EmitSignal(SignalName.CraftCloseRequested);
        CraftWindow.SlotDropped += (slot, bagSlot) => EmitSignal(SignalName.CraftSlotDropped, slot, bagSlot);
        CraftWindow.SlotTakeRequested += slot => EmitSignal(SignalName.CraftSlotTakeRequested, slot);
        CraftWindow.SlotRejected += text => _systemFeed.Announce(text);
        CraftWindow.StartRequested += () => EmitSignal(SignalName.CraftStartRequested);
        CraftWindow.StopRequested += () => EmitSignal(SignalName.CraftStopRequested);
        CraftWindow.BetRequested += isBig => EmitSignal(SignalName.CraftBetRequested, isBig);
        CraftWindow.RunAdded += () => EmitSignal(SignalName.CraftRunAdded);
        CraftWindow.RunRemoved += () => EmitSignal(SignalName.CraftRunRemoved);
        InventoryWindow.CraftPutRequested += bagSlot => EmitSignal(SignalName.CraftBagItemPutRequested, bagSlot);
        TradeWindow.CancelRequested += () => EmitSignal(SignalName.TradeCancelRequested);
        TradeWindow.ItemPutRequested += (tradeSlot, bagSlot, count) =>
            EmitSignal(SignalName.TradeItemPutRequested, tradeSlot, bagSlot, count);
        TradeWindow.GoldSetRequested += gold => EmitSignal(SignalName.TradeGoldSetRequested, gold);
        TradeWindow.LockRequested += () => EmitSignal(SignalName.TradeLockRequested);
        TradeWindow.ConfirmRequested += () => EmitSignal(SignalName.TradeConfirmRequested);
        InventoryWindow.TradeItemDropped += tradeSlot => EmitSignal(SignalName.TradeItemTakeRequested, tradeSlot);
        StallSetupWindow.CloseRequested += () => EmitSignal(SignalName.StallCloseRequested);
        StallSetupWindow.SetUpRequested += name => EmitSignal(SignalName.StallSetUpRequested, name);
        StallSetupWindow.OfflineModeRequested += () => EmitSignal(SignalName.StallOfflineModeRequested);
        StallSetupWindow.ItemPutRequested += (slot, bagSlot, count, price) =>
            EmitSignal(SignalName.StallItemPutRequested, slot, bagSlot, count, price);
        StallWindow.CloseRequested += () => EmitSignal(SignalName.StallViewCloseRequested);
        StallWindow.BuyRequested += (slot, count, bagSlot) =>
            EmitSignal(SignalName.StallBuyRequested, slot, count, bagSlot);
        InventoryWindow.StallItemDropped += DropStallItem;
        NpcDialogWindow.CloseRequested += () => EmitSignal(SignalName.NpcDialogCloseRequested);
        NpcDialogWindow.OptionSelected += index => EmitSignal(SignalName.NpcDialogOptionSelected, index);
        NpcDialogWindow.FocusMoveRequested += step => EmitSignal(SignalName.NpcDialogFocusMoveRequested, step);
        NpcDialogWindow.FocusedRowSelectRequested += () => EmitSignal(SignalName.NpcDialogFocusedRowSelectRequested);
        NpcDialogWindow.LinkClicked += partIndex => EmitSignal(SignalName.NpcDialogLinkClicked, partIndex);
        NpcDialogWindow.ObjectiveLinkClicked += (objectiveIndex, partIndex) =>
            EmitSignal(SignalName.NpcDialogObjectiveLinkClicked, objectiveIndex, partIndex);
        NpcDialogWindow.QuestSelected += index => EmitSignal(SignalName.NpcDialogQuestSelected, index);
        NpcDialogWindow.RewardSelected += index => EmitSignal(SignalName.NpcDialogRewardSelected, index);
        NpcDialogWindow.BackRequested += () => EmitSignal(SignalName.NpcDialogBackRequested);
        NpcDialogWindow.QuestPageConfirmed += () => EmitSignal(SignalName.NpcDialogQuestPageConfirmed);
        QuestWindow.CloseRequested += CloseQuestWindow;
        QuestWindow.QuestSelected += questId => EmitSignal(SignalName.QuestSelected, questId);
        QuestWindow.AbandonConfirmed += questId => EmitSignal(SignalName.QuestAbandonConfirmed, questId);
        QuestWindow.PinToggled += questId => EmitSignal(SignalName.QuestPinToggled, questId);
        QuestWindow.AutoPinToggled += isOn => EmitSignal(SignalName.QuestAutoPinToggled, isOn);
        QuestWindow.LinkClicked += partIndex => EmitSignal(SignalName.QuestLinkClicked, partIndex);
        QuestWindow.ObjectiveLinkClicked += EmitQuestObjectiveLinkClicked;
        DeathWindow.TownRespawnRequested += () => EmitSignal(SignalName.TownRespawnRequested);
        DeathWindow.ReviveOfferAnswered += isAccepted => EmitSignal(SignalName.ReviveOfferAnswered, isAccepted);
        LaunchListWindow.ShipSelected += (npcId, listType, shipIndex) =>
            EmitSignal(SignalName.DockShipSelected, npcId, listType, shipIndex);
        LaunchListWindow.Cancelled += npcId => EmitSignal(SignalName.DockListCancelled, npcId);
        ShipFrame.InfoRequested += ToggleShipInfo;
        ShipInfoWindow.CargoItemMoveRequested += (source, destination) =>
            EmitSignal(SignalName.CargoItemMoveRequested, source, destination);
        ShipInfoWindow.CargoItemSplitRequested += (source, count, destination) =>
            EmitSignal(SignalName.CargoItemSplitRequested, source, count, destination);
        ShipInfoWindow.CargoItemThrowRequested += (source, count) =>
            EmitSignal(SignalName.CargoItemThrowRequested, source, count);
        ShipBuildWindow.PartStepRequested += (slot, direction) =>
            EmitSignal(SignalName.ShipBuildPartStepRequested, slot, direction);
        ShipBuildWindow.BuildRequested += name => EmitSignal(SignalName.ShipBuildRequested, name);
        ShipBuildWindow.Cancelled += () => EmitSignal(SignalName.ShipBuildCancelled);
        Minimap.MapClicked += mapPoint => EmitSignal(SignalName.MapClicked, mapPoint);
        MapWindow.MapClicked += mapPoint => EmitSignal(SignalName.MapClicked, mapPoint);
        MapWindow.CloseRequested += CloseMap;
        NpcListWindow.MapClicked += mapPoint => EmitSignal(SignalName.MapClicked, mapPoint);
        NpcListWindow.CloseRequested += CloseNpcList;
        NpcListWindow.MonsterInfoRequested += monsterId => EmitSignal(SignalName.MonsterInfoRequested, monsterId);
        SkillWindow.SkillUpgradeRequested += skillId => EmitSignal(SignalName.SkillUpgradeRequested, skillId);
        CharacterInfoWindow.StatPointSpendRequested += stat =>
            EmitSignal(SignalName.StatPointSpendRequested, Variant.From(stat));
        MonsterInfoWindow.LootFilterChanged += (itemId, isShown) =>
            EmitSignal(SignalName.LootFilterChanged, itemId, isShown);
        SkillWindow.SkillUseRequested += skillId => EmitSignal(SignalName.SkillUseRequested, skillId);
        HotbarView.SlotRefused += text => _systemFeed.Write(text);
        PlayerMenu.FightRequested += (kind, targetId, targetHandle) =>
            EmitSignal(SignalName.FightRequested, Variant.From(kind), targetId, targetHandle);
        PlayerMenu.PartyInviteRequested += targetName => EmitSignal(SignalName.PartyInviteRequested, targetName);
        PlayerMenu.TradeRequested += targetId => EmitSignal(SignalName.TradeRequested, targetId);
        PlayerMenu.StallViewRequested += sellerId => EmitSignal(SignalName.StallViewRequested, sellerId);
        PlayerMenu.FollowRequested += targetId => EmitSignal(SignalName.FollowRequested, targetId);
        PlayerMenu.PartyLeaveRequested += () => EmitSignal(SignalName.PartyLeaveRequested);
        PlayerMenu.PartyKickRequested += memberId => EmitSignal(SignalName.PartyKickRequested, memberId);
        PlayerMenu.PrivateMessageRequested += ChatPanel.OpenPrivateMessageTab;
        PlayerFrame.MenuRequested += position => EmitSignal(SignalName.OwnMenuRequested, position);
        PlayerFrame.Clicked += () => EmitSignal(SignalName.PlayerFrameClicked);
        FightInviteWindow.Answered += isAccepted => EmitSignal(SignalName.FightInviteAnswered, isAccepted);
        ChatPanel.SendRequested += (channel, text) =>
            EmitSignal(SignalName.ChatSendRequested, Variant.From(channel), text);
        ChatPanel.PrivateMessageSendRequested += (targetName, text) =>
            EmitSignal(SignalName.ChatPrivateMessageSendRequested, targetName, text);
        ChatPanel.NameMenuRequested += (playerName, position) =>
            EmitSignal(SignalName.ChatNameMenuRequested, playerName, position);
        GuildWindow.CloseRequested += CloseGuildWindow;
        GuildWindow.MemberMenuRequested += (memberName, position) =>
            EmitSignal(SignalName.GuildMemberMenuRequested, memberName, position);
        GuildWindow.ApproveRequested += characterId => EmitSignal(SignalName.GuildApproveRequested, characterId);
        GuildWindow.RejectRequested += characterId => EmitSignal(SignalName.GuildRejectRequested, characterId);
        GuildWindow.KickRequested += characterId => EmitSignal(SignalName.GuildKickRequested, characterId);
        GuildWindow.PermissionChangeRequested += (characterId, permission) =>
            EmitSignal(SignalName.GuildPermissionChangeRequested, characterId, Variant.From(permission));
        GuildWindow.MottoChangeRequested += motto => EmitSignal(SignalName.GuildMottoChangeRequested, motto);
        GuildWindow.LeaveRequested += () => EmitSignal(SignalName.GuildLeaveRequested);
        GuildWindow.DisbandRequested += password => EmitSignal(SignalName.GuildDisbandRequested, password);
        GuildWindow.VisibilityChanged += () => WindowBar.SetActionPressed(GuildWindowAction, GuildWindow.Visible);
        GuildWindow.VaultRequested += () => EmitSignal(SignalName.VaultRequested);
        GuildWindow.VaultLogRequested += () => EmitSignal(SignalName.VaultLogRequested);
        GuildWindow.VaultLogPager.PreviousRequested += () => EmitSignal(SignalName.VaultLogPreviousPageRequested);
        GuildWindow.VaultLogPager.NextRequested += () => EmitSignal(SignalName.VaultLogNextPageRequested);
        GuildWindow.VaultView.StorageGrid.DepositRequested += (bagSlot, count, slot) =>
            EmitSignal(SignalName.VaultDepositRequested, bagSlot, count, slot);
        GuildWindow.VaultView.StorageGrid.WithdrawalRequested += (slot, count, bagSlot) =>
            EmitSignal(SignalName.VaultWithdrawalRequested, slot, count, bagSlot);
        GuildWindow.VaultView.StorageGrid.RearrangeRequested += (source, destination) =>
            EmitSignal(SignalName.VaultRearrangeRequested, source, destination);
        GuildWindow.VaultGoldActions.DepositRequested += gold =>
            EmitSignal(SignalName.VaultGoldDepositRequested, gold);
        GuildWindow.VaultGoldActions.WithdrawalRequested += gold =>
            EmitSignal(SignalName.VaultGoldWithdrawalRequested, gold);
        GuildCreateWindow.CreateRequested += (guildName, password) =>
            EmitSignal(SignalName.GuildCreateRequested, guildName, password);
        GuildCreateWindow.Cancelled += () => EmitSignal(SignalName.GuildCreateCancelled);
        GuildListWindow.CloseRequested += CloseGuildList;
        GuildListWindow.ApplyRequested += guildId => EmitSignal(SignalName.GuildApplyRequested, guildId);
        GuildApplicationConfirmPopup.Confirmed += () => AnswerGuildApplicationConfirm(true);
        GuildApplicationConfirmPopup.Closed += () => AnswerGuildApplicationConfirm(false);
        GuildWarWindow.CloseRequested += CloseGuildWar;
        GuildWarWindow.BidRequested += (rank, bid) => EmitSignal(SignalName.GuildWarBidRequested, rank, bid);

        WindowBar.WindowToggleRequested += action => EmitSignal(SignalName.WindowToggleRequested, action);
        WindowBar.GameMenuRequested += () => EmitSignal(SignalName.GameMenuRequested);

        _zoneBannerDefaultY = ZoneBanner.Position.Y;

        LinkWindowActions();
    }

    public StringName? FindWindowAction(InputEvent inputEvent)
    {
        return _windowsByAction.Keys.FirstOrDefault(action => inputEvent.IsActionPressed(action, exactMatch: true));
    }

    public void ToggleWindow(StringName action)
    {
        _windowsByAction[action].Toggle();
    }

    private void LinkWindowActions()
    {
        foreach (var window in GetChildren().OfType<WindowFrame>())
        {
            var action = window.ToggleAction;

            if (action.IsEmpty)
            {
                continue;
            }

            if (_windowsByAction.TryGetValue(action, out var linked))
            {
                Log.Error($"{window.Name} is not linked to {action}: {linked.Name} has the same toggle action");
            }
            else
            {
                _windowsByAction.Add(action, window);
                window.VisibilityChanged += () => WindowBar.SetActionPressed(action, window.Visible);
            }
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;

        NpcShopWindow.SetPlayer(player);
        BankWindow.SetPlayer(player);
        GuildWindow.SetPlayer(player);
        SeaTradeWindow.SetPlayer(player);
        BlackMarketWindow.SetPlayer(player);
        BlacksmithWindow.SetPlayer(player);
        CraftWindow.SetPlayer(player);
        TradeWindow.SetPlayer(player);
        StallSetupWindow.SetPlayer(player);
        StallWindow.SetPlayer(player);
        NpcShopTradeBox.SetGold(player.Gold);
        PlayerFrame.ShowCharacter(player, _jobTable);
        FairyFrame.ShowPlayer(player);
        InventoryWindow.ShowPlayer(player);
        ShipInfoWindow.SetPlayer(player);
        NpcDialogWindow.SetPlayer(player);
        ChatPanel.SetPlayer(player);
        QuestWindow.SetPlayer(player);
        MonsterInfoWindow.SetPlayer(player);
        BossPanel.SetPlayer(player);
        SkillWindow.SetPlayer(player);
        CharacterInfoWindow.SetPlayer(player);
        HotbarView.SetPlayer(player);

        Stack.Position = new Vector2(Stack.Position.X, FairyFrame.Visible
            ? FairyFrame.Position.Y + FairyFrame.Size.Y + FairyFrameMarginBottom + StackSeparation
            : PlayerFrame.Position.Y + PlayerFrame.Size.Y + StackSeparation);
    }

    public void SetShip(CharacterState? ship)
    {
        ShipFrame.Visible = ship != null;
        SkillWindow.IsOnShip = ship != null;
        HotbarView.IsOnShip = ship != null;

        if (ship != null)
        {
            ShipFrame.ShowShip(ship);
            ShipInfoWindow.ShowShip(ship);
        }
    }

    public void ToggleShipInfo()
    {
        if (ShipInfoWindow.IsOpen)
        {
            CloseShipInfo();

            return;
        }

        EmitSignal(SignalName.ShipInfoRequested);
    }

    public void OpenShipInfo(ShipInfo info, CharacterState ship, ShipCargo cargo)
    {
        ShipInfoWindow.Open(info, ship, cargo);
    }

    public void ShowCargo(ShipCargo cargo)
    {
        ShipInfoWindow.ShowCargo(cargo);

        if (cargo == _seaTradeCargo)
        {
            RefreshSeaTrade();
        }
    }

    public void CloseShipInfo()
    {
        ShipInfoWindow.Close();
    }

    public void OpenShipBuild(ShipBuildDraft draft)
    {
        EndRepair();
        ShipBuildWindow.Open(draft);
    }

    public void ShowShipBuildChange(ShipBuildDraft draft)
    {
        ShipBuildWindow.ShowChange(draft);
    }

    public void CloseShipBuild()
    {
        ShipBuildWindow.Close();
    }

    public void CancelShipBuild()
    {
        ShipBuildWindow.Cancel();
    }

    public void ShowParty(IReadOnlyList<PartyMember> members, bool isPlayerLeader)
    {
        PlayerFrame.SetLeader(isPlayerLeader);

        RemoveLeftFrames(members);

        for (var index = 0; index < members.Count; index++)
        {
            var frame = FindOrAddFrame(members[index].CharacterId);

            PartyFrames.MoveChild(frame, index);
            frame.ShowMember(members[index]);
        }

        PartyBlock.Visible = members.Count > 0;
    }

    public void SetPartyMemberStates(uint characterId, IReadOnlyList<SkillState> states)
    {
        if (_partyFrames.TryGetValue(characterId, out var frame))
        {
            frame.SetStates(states);
        }
    }

    public void SetMainCharacterStates(SkillStateList states)
    {
        if (_mainCharacterStates != null)
        {
            _mainCharacterStates.Changed -= UpdateStateIcons;
            _mainCharacterStates.Changed -= UpdateToggledCells;
        }

        _mainCharacterStates = states;
        _stateIconOrder = new StateIconOrder();
        states.Changed += UpdateStateIcons;
        states.Changed += UpdateToggledCells;

        UpdateStateIcons(null);
        UpdateToggledCells(null);
    }

    public override void _Input(InputEvent received)
    {
        if (!_repair.IsActive || received is not InputEventMouseButton { Pressed: true } click)
        {
            return;
        }

        var isOverControl = GetViewport().FindHoveredBlockingControl() != null;

        if (!RepairState.EndsOnPress(click.ButtonIndex, isOverControl))
        {
            return;
        }

        EndRepair();

        if (click.ButtonIndex == MouseButton.Right && isOverControl)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (_repair.IsActive && !_worldCursorService.IsHolding)
        {
            _worldCursorService.Hold(WorldCursor.Repair);
        }

        UpdatePosition();
    }

    public override void _ExitTree()
    {
        EndRepair();
    }

    public void StartRepair()
    {
        _repair.Start(InventoryWindow.Visible);

        CloseNpcShop();
        InventoryWindow.IsRepairing = true;
        InventoryWindow.Show();
        _worldCursorService.Hold(WorldCursor.Repair);
    }

    public void EndRepair()
    {
        var end = _repair.End();

        if (!end.IsEnded)
        {
            return;
        }

        InventoryWindow.IsRepairing = false;
        _worldCursorService.Release();

        if (end.ClosesBag)
        {
            InventoryWindow.Hide();
        }
    }

    public void ConfirmRepair(string itemName, int gold)
    {
        if (!InventoryWindow.Visible)
        {
            EmitSignal(SignalName.ItemRepairAnswered, false);

            return;
        }

        _isRepairAnswerPending = true;
        RepairConfirmPopup.Open(itemName, gold);
    }

    public void ShowInventory(CharacterInventory inventory)
    {
        _inventory = inventory;

        InventoryWindow.ShowInventory(inventory);
        FairyFrame.SetInventory(inventory);
        NpcShopTradeBox.Close();
        RefreshBank();
        RefreshVault();
        RefreshSeaTrade();
        RefreshBlackMarket();
        RefreshBlacksmith();
        RefreshCraft();
        RefreshTrade();
        StallSetupWindow.SetInventory(inventory);
        StallWindow.SetInventory(inventory);
        RefreshStallSetup();
    }

    public void OpenBlacksmith(BlacksmithSession blacksmith)
    {
        EndRepair();

        _blacksmith = blacksmith;

        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        InventoryWindow.IsBlacksmithOpen = true;
        BlacksmithWindow.Show();
        RefreshBlacksmith();
        BlacksmithWindow.ResetSize();
        BlacksmithWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - BlacksmithWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshBlacksmith()
    {
        if (_blacksmith is not { IsOpen: true } blacksmith || _inventory == null || !BlacksmithWindow.IsOpen)
        {
            return;
        }

        BlacksmithWindow.SetSession(blacksmith, _inventory);
        InventoryWindow.SetUsedBagSlots(blacksmith.UsedBagSlots);
    }

    public void OpenBlacksmithCostConfirm()
    {
        RefreshBlacksmith();
        BlacksmithWindow.OpenCostConfirm();
    }

    public void OpenBlacksmithCombineConfirm()
    {
        RefreshBlacksmith();
        BlacksmithWindow.OpenCombineConfirm();
    }

    public void CloseBlacksmith()
    {
        _blacksmith = null;

        InventoryWindow.IsBlacksmithOpen = false;
        InventoryWindow.SetUsedBagSlots([]);
        BlacksmithWindow.Hide();
    }

    public void OpenCraft(CraftSession craft)
    {
        EndRepair();

        _craft = craft;

        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        InventoryWindow.IsCraftOpen = true;
        CraftWindow.Show();
        RefreshCraft();
        CraftWindow.ResetSize();
        CraftWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - CraftWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshCraft()
    {
        if (_craft is not { IsOpen: true } craft || _inventory == null || !CraftWindow.IsOpen)
        {
            return;
        }

        CraftWindow.SetSession(craft, _inventory);
        InventoryWindow.SetUsedBagSlots(craft.UsedBagSlots);
    }

    public void CloseCraft()
    {
        _craft = null;

        InventoryWindow.IsCraftOpen = false;
        InventoryWindow.SetUsedBagSlots([]);
        CraftWindow.Hide();
    }

    public void OpenTrade(TradeSession trade, string ownName, string partnerName)
    {
        EndRepair();

        _trade = trade;

        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        TradeWindow.Show();

        if (_inventory != null)
        {
            TradeWindow.ShowTrade(trade, _inventory, ownName, partnerName);
        }

        RefreshTrade();
        TradeWindow.ResetSize();
        TradeWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - TradeWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshTrade()
    {
        if (_trade is not { IsOpen: true } trade || _inventory == null || !TradeWindow.IsOpen)
        {
            return;
        }

        TradeWindow.Refresh();
        InventoryWindow.SetUsedBagSlots(trade.UsedBagSlots);
    }

    public void CloseTrade()
    {
        if (_trade == null)
        {
            return;
        }

        _trade = null;

        InventoryWindow.SetUsedBagSlots([]);
        InventoryWindow.Hide();
        TradeWindow.Hide();
    }

    public void OpenStallSetup(StallSetup setup, string sellerName)
    {
        EndRepair();
        CloseStallView();

        _stallSetup = setup;

        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        StallSetupWindow.Show();

        if (_inventory != null)
        {
            StallSetupWindow.ShowSetup(setup, _inventory, sellerName);
        }

        RefreshStallSetup();
        StallSetupWindow.ResetSize();
        StallSetupWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - StallSetupWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshStallSetup()
    {
        if (_stallSetup is not { IsActive: true } setup || !StallSetupWindow.IsOpen)
        {
            return;
        }

        StallSetupWindow.Refresh();
        InventoryWindow.SetUsedBagSlots(setup.UsedBagSlots);
    }

    public void WaitForStallOfflineMode()
    {
        if (StallSetupWindow.IsOpen)
        {
            StallSetupWindow.WaitForOfflineMode();
        }
    }

    public void ShowStallOfflineModeClosing()
    {
        StallSetupWindow.ShowOfflineModeClosing();
    }

    public void ShowStallSetupFailure(string text)
    {
        if (StallSetupWindow.IsOpen)
        {
            StallSetupWindow.ShowFailure(text);
        }
    }

    public void CloseStallSetup()
    {
        if (_stallSetup == null)
        {
            return;
        }

        _stallSetup = null;

        InventoryWindow.SetUsedBagSlots([]);
        StallSetupWindow.Hide();
    }

    public void OpenStallView(StallView view, string sellerName)
    {
        EndRepair();
        CloseStallSetup();

        _stallView = view;

        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        StallWindow.Show();

        if (_inventory != null)
        {
            StallWindow.ShowStall(view, _inventory, sellerName);
        }

        StallWindow.ResetSize();
        StallWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - StallWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshStallView()
    {
        if (_stallView is { IsOpen: true } && StallWindow.IsOpen)
        {
            StallWindow.Refresh();
        }
    }

    public void CloseStallView()
    {
        _stallView = null;

        StallWindow.Hide();
    }

    public void OpenBank(BankSession bank)
    {
        _bank = bank;

        EndRepair();
        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        CloseLaunchList();
        CancelShipBuild();
        ClosePlayerMenu();
        InventoryWindow.Show();
        InventoryWindow.IsBankOpen = true;
        BankWindow.Show();
        RefreshBank();
        BankWindow.ResetSize();
        BankWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - BankWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshBank()
    {
        if (_bank is { IsOpen: true } bank && BankWindow.IsOpen && _inventory != null)
        {
            BankWindow.ShowBank(bank, _inventory);
        }
    }

    public void CloseBank()
    {
        InventoryWindow.IsBankOpen = false;
        BankWindow.Hide();
    }

    public void OpenNpcShop(NpcShopSession shop)
    {
        EndRepair();

        _npcShop = shop;

        CloseSeaTrade();
        CloseBlackMarket();
        InventoryWindow.Show();
        InventoryWindow.IsSellingToShop = true;
        NpcShopTradeBox.Close();
        NpcShopWindow.ShowShop(shop);
        NpcShopWindow.ScrollToTop();
        NpcShopWindow.Show();
        NpcShopWindow.ResetSize();
        NpcShopWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - NpcShopWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void CloseNpcShop()
    {
        if (_npcShop != null && _npcShop.IsOpen)
        {
            _npcShop.Close();
        }

        InventoryWindow.IsSellingToShop = false;
        NpcShopTradeBox.Close();
        NpcShopWindow.Hide();
    }

    public void CloseNpcShopTradeBox()
    {
        NpcShopTradeBox.Close();
    }

    public void OpenSeaTrade(SeaTradeSession trade, ShipCargo cargo)
    {
        _seaTrade = trade;
        _seaTradeCargo = cargo;

        CloseNpcShop();
        CloseBlackMarket();
        SeaTradeWindow.Show();
        RefreshSeaTrade();
        SeaTradeWindow.ResetSize();
        SeaTradeWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - SeaTradeWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshSeaTrade()
    {
        if (_seaTrade is not { IsOpen: true } trade || _seaTradeCargo == null || !SeaTradeWindow.IsOpen)
        {
            return;
        }

        SeaTradeWindow.ShowTrade(trade, _seaTradeCargo, FindCommercePermit());
        UpdateSeaTradeBox(trade, _seaTradeCargo);
    }

    public void CloseSeaTrade()
    {
        if (_seaTrade is { IsOpen: true })
        {
            _seaTrade.Close();
        }

        _seaTradeCargo = null;

        if (SeaTradeWindow.IsOpen)
        {
            NpcShopTradeBox.Close();
        }

        SeaTradeWindow.Hide();
    }

    public void OpenBlackMarket(BlackMarketSession market)
    {
        _blackMarket = market;

        CloseNpcShop();
        CloseSeaTrade();
        InventoryWindow.Show();
        BlackMarketWindow.Show();
        RefreshBlackMarket();
        BlackMarketWindow.ResetSize();
        BlackMarketWindow.PlaceAt(new Vector2(
            InventoryWindow.Position.X - NpcShopGap - BlackMarketWindow.Size.X, InventoryWindow.Position.Y));
    }

    public void RefreshBlackMarket()
    {
        if (_blackMarket is { IsOpen: true } market && _inventory != null && BlackMarketWindow.IsOpen)
        {
            BlackMarketWindow.ShowMarket(market, _inventory);
        }
    }

    public void CloseBlackMarket()
    {
        _blackMarket?.Close();
        BlackMarketWindow.Hide();
    }

    public void CancelBlackMarketConfirm()
    {
        BlackMarketWindow.CancelConfirm();
    }

    public void RejectBagUnlockCode()
    {
        InventoryWindow.RejectUnlockCode();
    }

    public void ShowNpcDialog(NpcDialog dialog)
    {
        if (dialog.IsOpen)
        {
            EndRepair();
        }

        NpcDialogWindow.ShowDialog(dialog);
    }

    public void ConfirmNpcDialogAddress(string address)
    {
        NpcDialogWindow.ConfirmAddress(address);
    }

    public void ShowScreenText(string text)
    {
        ScreenText.ShowText(text);
    }

    public void ShowFollow(string targetName)
    {
        _localizer.Bind(FollowLabel, Label.PropertyName.Text, new LocalizedText("follow.following",
            new Dictionary<string, object> { ["name"] = targetName }));
        FollowLabel.Show();
    }

    public void HideFollow()
    {
        FollowLabel.Hide();
    }

    public void AddScrollText(string text, int count)
    {
        ScrollLine.Add(text, count);
    }

    public void ClearScrollLine()
    {
        ScrollLine.Clear();
    }

    public void ShowBroadcast(string text)
    {
        BroadcastBox.ShowBroadcast(text);
    }

    public void ShowPopupNotice(string text)
    {
        NoticePopup.Open(text);
    }

    public void ChangeChatClickThrough(bool isClickThrough)
    {
        ChatPanel.IsClickThrough = isClickThrough;
    }

    public void ShowZoneBanner(Destination destination)
    {
        ZoneBanner.ShowDestination(destination);
    }

    public void ShowLevelUp(int level)
    {
        ZoneBanner.ShowLevelUp(level);
    }

    public void HideZoneBanner()
    {
        ZoneBanner.Hide();
    }

    public void ChangeMap(MapImages images, IContentSource source, Vector2I mapSize, DestinationLookup destinations,
        string mapName)
    {
        Minimap.ChangeMap(images, source, mapSize, destinations);
        MapWindow.ChangeMap(images, source, mapSize, mapName);
    }

    public void SetMapPlaces(IReadOnlyList<MapAreaLabel> areaLabels, IReadOnlyList<NpcEntry> npcs,
        IReadOnlyList<MapSpawnArea> spawnAreas)
    {
        MapWindow.SetPlaces(areaLabels, npcs, spawnAreas);
    }

    public void SetNpcListPlaces(string mapName, IReadOnlyList<MapListRow> npcs, IReadOnlyList<MapListRow> monsters)
    {
        NpcListWindow.SetPlaces(mapName, npcs, monsters);
    }

    public void SetQuestPoints(IReadOnlyList<Vector2> questPoints)
    {
        Minimap.SetQuestPoints(questPoints);
        MapWindow.SetQuestPoints(questPoints);
    }

    public void UpdateMapPlayer(MapPlayer player, IEnumerable<MapCharacter> characters, Vector2? walkTarget,
        float cameraYaw)
    {
        Minimap.UpdatePlayer(player, characters, walkTarget, cameraYaw);
        MapWindow.UpdatePlayer(player, characters, walkTarget);
        NpcListWindow.SetPlayerLevel(player.Level);
    }

    public void CloseMap()
    {
        MapWindow.Hide();
    }

    public void CloseNpcList()
    {
        NpcListWindow.Hide();
    }

    public void ShowMonsterInfo(CharacterEntry monster)
    {
        MonsterInfoWindow.Open(monster);
    }

    public void SetDropRate(float rate)
    {
        MonsterInfoWindow.SetDropRate(rate);
    }

    public void SetExperienceRate(float rate)
    {
        MonsterInfoWindow.SetExperienceRate(rate);
    }

    public void CloseMonsterInfo()
    {
        MonsterInfoWindow.Hide();
    }

    public void OpenPlayerMenu(CharacterState player, CharacterState target, bool canParty, bool canTrade,
        bool isPlayerSelling, bool isTargetSelling, uint? followTargetId, Vector2 position)
    {
        PlayerMenu.Open(player, target, canParty, canTrade, isPlayerSelling, isTargetSelling, followTargetId,
            position);
    }

    public void OpenPartyMemberMenu(PartyMember member, bool isPlayerLeader, bool canParty, uint? followTargetId,
        Vector2 position)
    {
        PlayerMenu.OpenMember(member, isPlayerLeader, canParty, followTargetId, position);
    }

    public void OpenNameMenu(string playerName, PartyManager party, bool canParty, Vector2 position)
    {
        PlayerMenu.OpenName(playerName, party, canParty, position);
    }

    public void ClosePlayerMenu()
    {
        PlayerMenu.Close();
    }

    public void OpenFightInvite(FightInvitedEvent invite, FightKind kind, bool isInviter, string mainCharacterName)
    {
        FightInviteWindow.Open(invite, kind, isInviter, mainCharacterName);
    }

    public void DeclineFightInvite()
    {
        FightInviteWindow.Decline();
    }

    public void CloseFightInvite()
    {
        FightInviteWindow.Close();
    }

    public void SetBoss(Character? boss)
    {
        BossPanel.SetBoss(boss);
    }

    public void ShowDeathPrompt(DeathPrompt prompt)
    {
        DeathWindow.ShowPrompt(prompt);
    }

    public void ShowLaunchList(uint npcId, DockListType listType, IReadOnlyList<LaunchListEntry> entries)
    {
        EndRepair();
        LaunchListWindow.Open(npcId, listType, entries);
    }

    public void CloseLaunchList()
    {
        LaunchListWindow.Close();
    }

    public void SetQuestLog(QuestLog log, QuestPins pins)
    {
        _questLog = log;
        _questPins = pins;
        _collapsedQuestIds.IntersectWith(log.Quests.Select(quest => quest.QuestId));

        QuestWindow.SetLog(log, pins);
        ShowQuestCards(log, pins);
    }

    public void FlashQuestProgress(IReadOnlyList<QuestProgress> changes)
    {
        foreach (var change in changes)
        {
            if (_questCards.Find(card => card.Visible && card.QuestId == change.QuestId) is { } card)
            {
                card.FlashObjective(change.ObjectiveIndex);
            }

            QuestWindow.FlashObjective(change.QuestId, change.ObjectiveIndex);
        }
    }

    public void OpenQuestWindow(int questId)
    {
        QuestWindow.Show();
        EmitSignal(SignalName.QuestSelected, questId);
    }

    public void CloseQuestWindow()
    {
        QuestWindow.Hide();
    }

    public void CloseInventory()
    {
        InventoryWindow.Hide();
    }

    public void CloseSkillWindow()
    {
        SkillWindow.Hide();
    }

    public void CloseCharacterInfoWindow()
    {
        CharacterInfoWindow.Hide();
    }

    public void ShowGuildWindow(GuildSummary summary, IReadOnlyList<GuildApplicant> applicants,
        GuildMemberList members, uint playerId, Vault vault, CharacterInventory inventory)
    {
        _vault = vault;

        GuildWindow.ShowGuild(summary, applicants, members, playerId, vault, inventory);
    }

    public void RefreshVault()
    {
        GuildWindow.RefreshVault();
    }

    public void RefreshGuildWindow()
    {
        GuildWindow.Refresh();
    }

    public void ChangeGuildMotto(string motto)
    {
        GuildWindow.ChangeMotto(motto);
    }

    public void CloseGuildWindow()
    {
        GuildWindow.Hide();
    }

    public void OpenGuildCreate()
    {
        GuildCreateWindow.Open();
    }

    public void ShowGuildList(IReadOnlyList<GuildListRow> guilds)
    {
        GuildListWindow.ShowGuilds(guilds);
    }

    public void CloseGuildList()
    {
        GuildListWindow.Hide();
    }

    public void ShowGuildWar(GuildWar war)
    {
        GuildWarWindow.ShowWar(war);
    }

    public void CloseGuildWar()
    {
        GuildWarWindow.Hide();
    }

    public void ConfirmGuildApplication(string pendingGuildName)
    {
        _isGuildApplicationConfirmPending = true;
        GuildApplicationConfirmPopup.Open(_localizer.Text("guild.application-confirm.title"),
            _localizer.Text("guild.application-confirm.question", new Dictionary<string, object>
            {
                ["pending"] = pendingGuildName,
                ["guild"] = GuildListWindow.AppliedGuildName,
            }),
            _localizer.Text("guild.application-confirm.yes"), false,
            _localizer.Text("guild.application-confirm.no"));
    }

    public void CloseWindows()
    {
        GetViewport().GuiCancelDrag();

        EndRepair();
        CloseBank();
        CloseNpcShop();
        CloseSeaTrade();
        CloseBlackMarket();
        CloseInventory();
        CloseQuestWindow();
        CloseLaunchList();
        CloseShipInfo();
        CancelShipBuild();
        CloseMap();
        CloseNpcList();
        CloseSkillWindow();
        CloseCharacterInfoWindow();
        CloseGuildWindow();
        CloseGuildList();
        CloseGuildWar();
        GuildCreateWindow.Hide();
        CancelGuildApplicationConfirm();
        ClosePlayerMenu();
    }

    public void ShowInvites(IReadOnlyList<PendingInvite> invites)
    {
        while (_inviteCards.Count < invites.Count)
        {
            _inviteCards.Add(AddInviteCard());
        }

        for (var index = 0; index < _inviteCards.Count; index++)
        {
            _inviteCards[index].Visible = index < invites.Count;

            if (index < invites.Count)
            {
                _inviteCards[index].SetInvite(invites[index]);
            }
        }
    }

    private void DropStallItem(int stallSlot, int bagSlot)
    {
        if (StallSetupWindow.IsOpen)
        {
            EmitSignal(SignalName.StallItemTakeRequested, stallSlot);
        }
        else if (StallWindow.IsOpen)
        {
            StallWindow.OpenBuy(stallSlot, bagSlot);
        }
    }

    private void SelectNpcShopPage(int index)
    {
        if (_npcShop is not { IsOpen: true } shop)
        {
            return;
        }

        shop.SelectPage(index);
        NpcShopTradeBox.Close();
        NpcShopWindow.ShowShop(shop);
        NpcShopWindow.ScrollToTop();
    }

    private PreparedBuy? PrepareBuy(int shopItemIndex, int? destination)
    {
        if (_npcShop is not { IsOpen: true } shop || _inventory == null || _player == null)
        {
            return null;
        }

        var buy = shop.PrepareBuy(shopItemIndex, destination, _inventory, _itemTable, _player.Gold, out var failure);

        if (failure is { } reason)
        {
            _systemFeed.Announce(new LocalizedText(reason == BuyFailure.NotEnoughGold
                ? "npc-shop.not-enough-gold"
                : "error.item.bag-full"));
        }

        return buy;
    }

    private void OpenBuy(int shopItemIndex, int? destination, Rect2 cell)
    {
        if (PrepareBuy(shopItemIndex, destination) is { } buy)
        {
            var rarity = ItemTooltipMapper.RarityOf(buy.Item, ItemTooltipMapper.CreateBagItem(buy.Item, 1));

            NpcShopTradeBox.OpenBuy(buy, rarity, _player!.Gold, cell);
        }
    }

    private void BuyOne(int shopItemIndex)
    {
        if (PrepareBuy(shopItemIndex, null) is { } buy)
        {
            NpcShopTradeBox.Close();
            EmitSignal(SignalName.NpcShopBuyRequested, shopItemIndex, buy.BagSlot, 1);
        }
    }

    private void AnswerRepair(bool isAccepted)
    {
        if (!_isRepairAnswerPending)
        {
            return;
        }

        _isRepairAnswerPending = false;
        EmitSignal(SignalName.ItemRepairAnswered, isAccepted);
    }

    private void AnswerGuildApplicationConfirm(bool isConfirmed)
    {
        if (!_isGuildApplicationConfirmPending)
        {
            return;
        }

        _isGuildApplicationConfirmPending = false;
        EmitSignal(isConfirmed ? SignalName.GuildApplicationConfirmed : SignalName.GuildApplicationCancelled);
    }

    private void CancelGuildApplicationConfirm()
    {
        if (!_isGuildApplicationConfirmPending)
        {
            return;
        }

        GuildApplicationConfirmPopup.Hide();
        AnswerGuildApplicationConfirm(false);
    }

    private void RequestBankCloseOnBagClose()
    {
        if (!InventoryWindow.Visible && BankWindow.IsOpen)
        {
            EmitSignal(SignalName.BankCloseRequested);
        }
    }

    private IStorageAccess? FindVaultTarget()
    {
        return _vault is { HasDepositPermission: true } vault && GuildWindow.IsVaultOpen
            && !WindowsForBagItems.Any(window => window.Visible)
            ? vault
            : null;
    }

    private void DeclineRepairOnBagClose()
    {
        if (InventoryWindow.Visible || !_isRepairAnswerPending)
        {
            return;
        }

        RepairConfirmPopup.Hide();
        AnswerRepair(false);
    }

    private void RequestItemRepair(ItemPlace place, int slot)
    {
        var items = place == ItemPlace.Equipment ? _inventory?.Equipment : _inventory?.Bag;

        if (items == null || slot < 0 || slot >= items.Count || items[slot] is not { } instance
            || !_itemTable.TryGetById(instance.ItemId, out var item))
        {
            return;
        }

        if (!RepairState.CanRepair(item))
        {
            _systemFeed.Write(new LocalizedText("repair.unable",
                new Dictionary<string, object> { ["name"] = item.Name }));

            return;
        }

        EmitSignal(SignalName.ItemRepairRequested, Variant.From(place), slot);
    }

    private PreparedSale? PrepareSale(int bagSlot)
    {
        return _npcShop is { IsOpen: true } shop && _inventory != null
            ? shop.PrepareSale(bagSlot, _inventory, _itemTable)
            : null;
    }

    private void OpenSale(int bagSlot, Rect2 anchor)
    {
        if (PrepareSale(bagSlot) is { } sale)
        {
            NpcShopTradeBox.OpenSale(sale, ItemTooltipMapper.RarityOf(sale.Item, _inventory!.Bag[bagSlot]!), anchor);
        }
    }

    private void SellStack(int bagSlot)
    {
        if (PrepareSale(bagSlot) is { } sale)
        {
            NpcShopTradeBox.Close();
            EmitSignal(SignalName.NpcShopSellRequested, sale.BagSlot, sale.MaximumCount);
        }
    }

    private CommercePermit? FindCommercePermit()
    {
        return _inventory != null ? CommercePermit.Find(_inventory, _itemTable) : null;
    }

    private void AnnounceSeaTradeFailure(SeaTradeFailure failure)
    {
        _systemFeed.Announce(new LocalizedText(failure switch
        {
            SeaTradeFailure.SoldOut => "sea-trade.sold-out",
            SeaTradeFailure.PermitLevelTooLow => "sea-trade.permit-level-too-low",
            SeaTradeFailure.NotEnoughGold => "npc-shop.not-enough-gold",
            SeaTradeFailure.CargoFull => "sea-trade.cargo-full",
            SeaTradeFailure.NotBought => "sea-trade.not-bought",
            _ => throw new System.ArgumentOutOfRangeException(nameof(failure), failure, null),
        }));
    }

    private PreparedBuy? PrepareSeaTradeBuy(int index, int? cargoSlot, bool showsFailure)
    {
        if (_seaTrade is not { IsOpen: true } trade || _seaTradeCargo == null || _player == null)
        {
            return null;
        }

        var buy = trade.PrepareBuy(index, cargoSlot, _seaTradeCargo, _itemTable, _player.Gold, FindCommercePermit(),
            out var failure);

        if (showsFailure && failure is { } reason)
        {
            AnnounceSeaTradeFailure(reason);
        }

        return buy;
    }

    private void OpenSeaTradeBuy(int index, int? cargoSlot, Rect2 anchor)
    {
        if (PrepareSeaTradeBuy(index, cargoSlot, true) is { } buy)
        {
            var rarity = ItemTooltipMapper.RarityOf(buy.Item, ItemTooltipMapper.CreateBagItem(buy.Item, 1));

            NpcShopTradeBox.OpenBuy(buy, rarity, _player!.Gold, anchor);
        }
    }

    private void BuyOneSeaTradeItem(int index)
    {
        if (PrepareSeaTradeBuy(index, null, true) is { } buy)
        {
            NpcShopTradeBox.Close();
            EmitSignal(SignalName.SeaTradeBuyRequested, index, buy.BagSlot, 1);
        }
    }

    private void OpenCargoSale(int cargoSlot, Rect2 anchor)
    {
        if (_seaTrade is not { IsOpen: true } trade || _seaTradeCargo?.ItemAt(cargoSlot) is not { } stack)
        {
            return;
        }

        if (trade.PrepareSale(cargoSlot, _seaTradeCargo, _itemTable, FindCommercePermit(), out var failure) is
            { } sale)
        {
            NpcShopTradeBox.OpenSale(sale, ItemTooltipMapper.RarityOf(sale.Item, stack), anchor);
        }
        else if (failure is { } reason)
        {
            AnnounceSeaTradeFailure(reason);
        }
    }

    private void UpdateSeaTradeBox(SeaTradeSession trade, ShipCargo cargo)
    {
        if (!NpcShopTradeBox.IsOpen || _player == null)
        {
            return;
        }

        if (NpcShopTradeBox.Buy is { } openBuy)
        {
            var buy = PrepareSeaTradeBuy(openBuy.ShopItemIndex, openBuy.BagSlot, false);

            if (buy == null || buy.Item.Id != openBuy.Item.Id)
            {
                NpcShopTradeBox.Close();
            }
            else
            {
                NpcShopTradeBox.UpdateTrade(buy, _player.Gold);
            }
        }
        else if (NpcShopTradeBox.Sale is { } openSale)
        {
            var sale = trade.PrepareSale(openSale.BagSlot, cargo, _itemTable, FindCommercePermit(), out _);

            if (sale == null || sale.Item.Id != openSale.Item.Id)
            {
                NpcShopTradeBox.Close();
            }
            else
            {
                NpcShopTradeBox.UpdateTrade(sale);
            }
        }
    }

    private void RequestBlackMarketExchange(int index)
    {
        if (_blackMarket is not { IsOpen: true } market || _inventory == null)
        {
            return;
        }

        if (market.Exchange(index, _inventory, out var failure) != null)
        {
            BlackMarketWindow.RequestExchange(index);

            return;
        }

        if (failure is { } reason)
        {
            _systemFeed.Announce(new LocalizedText(reason switch
            {
                BlackMarketFailure.NotEnoughItems => "black-market.not-enough-items",
                BlackMarketFailure.BagFull => "error.item.bag-full",
                BlackMarketFailure.BagLocked => "error.item.bag-locked",
                _ => throw new System.ArgumentOutOfRangeException(nameof(reason), reason, null),
            }));
        }
    }

    private void UpdateStateIcons(SkillStateChange? change)
    {
        _stateIconOrder.Change(_mainCharacterStates?.States ?? []);
        HelpfulStateIcons.SetStates(_stateIconOrder.Helpful);
        HarmfulStateIcons.SetStates(_stateIconOrder.Harmful);
    }

    private void UpdateToggledCells(SkillStateChange? change)
    {
        HotbarView.SetSkillStates(_mainCharacterStates!);
        SkillWindow.SetSkillStates(_mainCharacterStates!);
        InventoryWindow.SetSkillStates(_mainCharacterStates!);
    }

    private void RemoveLeftFrames(IReadOnlyList<PartyMember> members)
    {
        var leftIds = _partyFrames.Keys
            .Where(characterId => members.All(member => member.CharacterId != characterId))
            .ToList();

        foreach (var characterId in leftIds)
        {
            var frame = _partyFrames[characterId];

            _partyFrames.Remove(characterId);
            PartyFrames.RemoveChild(frame);
            frame.QueueFree();
        }
    }

    private PartyFrame FindOrAddFrame(uint characterId)
    {
        if (_partyFrames.TryGetValue(characterId, out var frame))
        {
            return frame;
        }

        frame = PartyFrameScene.Instantiate<PartyFrame>();
        frame.Setup(_characterTable, _modelFactory, _rigTable, _itemTable, _textureCache, _localizer);
        frame.StateIcons.Tooltip = HelpfulStateIcons.Tooltip;
        frame.MenuRequested += (memberId, position) =>
            EmitSignal(SignalName.PartyMemberMenuRequested, memberId, position);
        frame.FollowRequested += memberId => EmitSignal(SignalName.PartyMemberFollowRequested, memberId);
        frame.Clicked += memberId => EmitSignal(SignalName.PartyFrameClicked, memberId);

        PartyFrames.AddChild(frame);
        _partyFrames[characterId] = frame;

        return frame;
    }

    private void EmitQuestObjectiveLinkClicked(int questId, int objectiveIndex, int partIndex)
    {
        EmitSignal(SignalName.QuestObjectiveLinkClicked, questId, objectiveIndex, partIndex);
    }

    private void ShowQuestCards(QuestLog log, QuestPins pins)
    {
        var quests = pins.PinnedQuestIds.Select(log.Find).OfType<LoggedQuest>()
            .Where(quest => QuestWindow.FindName(quest) != null)
            .ToList();

        while (_questCards.Count < quests.Count)
        {
            var card = QuestCardScene.Instantiate<QuestCard>();

            card.Setup(_localizer);
            card.CollapseToggled += ToggleQuestCard;
            card.OpenRequested += OpenQuestWindow;
            card.ObjectiveLinkClicked += EmitQuestObjectiveLinkClicked;
            QuestCards.AddChild(card);
            _questCards.Add(card);
        }

        for (var index = 0; index < _questCards.Count; index++)
        {
            _questCards[index].Visible = index < quests.Count;

            if (index >= quests.Count)
            {
                continue;
            }

            var quest = quests[index];
            var lines = quest.Details is { } details
                ? ObjectiveLine.Map(details.Objectives, _itemTable, _characterTable)
                : [];

            _questCards[index].SetQuest(quest.QuestId, quest.Title ?? QuestWindow.FindName(quest)!, quest.State,
                lines, _collapsedQuestIds.Contains(quest.QuestId));
        }
    }

    private void ToggleQuestCard(int questId)
    {
        if (!_collapsedQuestIds.Remove(questId))
        {
            _collapsedQuestIds.Add(questId);
        }

        if (_questLog != null && _questPins != null)
        {
            ShowQuestCards(_questLog, _questPins);
        }
    }

    private InviteCard AddInviteCard()
    {
        var card = InviteCardScene.Instantiate<InviteCard>();

        card.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        card.Setup(_localizer);
        card.Accepted += (kind, inviterId) => EmitSignal(SignalName.InviteAccepted, Variant.From(kind), inviterId);
        card.Declined += (kind, inviterId) => EmitSignal(SignalName.InviteDeclined, Variant.From(kind), inviterId);

        InviteCards.AddChild(card);

        return card;
    }

    private void UpdatePosition()
    {
        var minimumY = BroadcastBox.Visible
            ? BroadcastBox.GetGlobalRect().End.Y - GlobalPosition.Y + BroadcastBoxGap
            : 0f;

        ZoneBanner.Position = ZoneBanner.Position with { Y = Mathf.Max(_zoneBannerDefaultY, minimumY) };
    }
}
