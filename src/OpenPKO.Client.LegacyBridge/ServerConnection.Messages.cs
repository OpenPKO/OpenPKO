using OpenPKO.Client.LegacyBridge.Account;
using OpenPKO.Client.LegacyBridge.Bank;
using OpenPKO.Client.LegacyBridge.BlackMarket;
using OpenPKO.Client.LegacyBridge.Craft;
using OpenPKO.Client.LegacyBridge.Forge;
using OpenPKO.Client.Messages.Forge.Commands;
using OpenPKO.Client.Messages.Forge.Data;
using OpenPKO.Client.LegacyBridge.SeaTrade;
using OpenPKO.Client.LegacyBridge.Ships;
using OpenPKO.Client.Messages.Bank.Commands;
using OpenPKO.Client.Messages.BlackMarket.Commands;
using OpenPKO.Client.Messages.SeaTrade.Commands;
using OpenPKO.Client.LegacyBridge.Chat;
using OpenPKO.Client.LegacyBridge.Friends;
using OpenPKO.Client.LegacyBridge.Guild;
using OpenPKO.Client.LegacyBridge.Inventory;
using OpenPKO.Client.LegacyBridge.NpcDialog;
using OpenPKO.Client.LegacyBridge.NpcShop;
using OpenPKO.Client.LegacyBridge.Party;
using OpenPKO.Client.LegacyBridge.Play;
using OpenPKO.Client.LegacyBridge.Quests;
using OpenPKO.Client.LegacyBridge.Repair;
using OpenPKO.Client.LegacyBridge.Stall;
using OpenPKO.Client.LegacyBridge.Trade;
using OpenPKO.Client.Messages.Account.Commands;
using OpenPKO.Client.Messages.Ships.Commands;
using OpenPKO.Client.Messages.Chat.Commands;
using OpenPKO.Client.Messages.Craft.Commands;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Inventory.Commands;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcShop.Commands;
using OpenPKO.Client.Messages.Party.Commands;
using OpenPKO.Client.Messages.Play.Commands;
using OpenPKO.Client.Messages.Quests.Commands;
using OpenPKO.Client.Messages.Repair.Commands;
using OpenPKO.Client.Messages.Stall.Commands;
using OpenPKO.Client.Messages.Trade.Commands;
using OpenPKO.Legacy.Protocol;
using OpenPKO.Legacy.Protocol.Packets;

namespace OpenPKO.Client.LegacyBridge
{
    public partial class ServerConnection
    {
        private void RegisterMessages(GateSettings settings)
        {
            AddDecoder(Opcode.LoginReply, LoginDecoder.Decode);
            AddEncoder<LogInCommand>(Opcode.Login, new LoginEncoder(settings).Encode);
            AddEncoder<CreateSecurityCodeCommand>(Opcode.CreateSecondPassword, CreateSecurityCodeEncoder.Encode);
            AddDecoder(Opcode.CreateSecondPasswordReply, CreateSecurityCodeDecoder.Decode);
            AddEncoder<ChangeSecurityCodeCommand>(Opcode.ChangeSecondPassword, ChangeSecurityCodeEncoder.Encode);
            AddDecoder(Opcode.ChangeSecondPasswordReply, ChangeSecurityCodeDecoder.Decode);
            AddEncoder<CreateCharacterCommand>(Opcode.CreateCharacter, CreateCharacterEncoder.Encode);
            AddDecoder(Opcode.CreateCharacterReply, CreateCharacterDecoder.Decode);
            AddEncoder<DeleteCharacterCommand>(Opcode.DeleteCharacter, DeleteCharacterEncoder.Encode);
            AddDecoder(Opcode.DeleteCharacterReply, DeleteCharacterDecoder.Decode);
            AddDecoder(Opcode.BeginPlayReply, BeginPlayDecoder.Decode);
            AddDecoder(Opcode.EnterMap, EnterMapDecoder.Decode);
            AddEncoder<BeginPlayCommand>(Opcode.BeginPlay, BeginPlayEncoder.Encode);
            AddEncoder<EndPlayCommand>(Opcode.EndPlay, EndPlayEncoder.Encode);
            AddDecoder(Opcode.EndPlayReply, EndPlayDecoder.Decode);
            AddDecoder(Opcode.CharacterBeginSee, CharacterBeginSeeDecoder.Decode);
            AddDecoder(Opcode.CharacterEndSee, CharacterEndSeeDecoder.Decode);
            AddDecoder(Opcode.SideInfo, SideInfoDecoder.Decode);
            AddDecoder(Opcode.ItemBeginSee, ItemBeginSeeDecoder.Decode);
            AddDecoder(Opcode.ItemEndSee, ItemEndSeeDecoder.Decode);
            AddDecoder(Opcode.AreaStateBeginSee, AreaStateDecoder.DecodeCellStates);
            AddDecoder(Opcode.AreaStateEndSee, AreaStateDecoder.DecodeCellOutOfSight);
            AddDecoder(Opcode.NotiAction, ActionNoticeDecoder.Decode);
            AddDecoder(Opcode.AttributeSync, AttributeSyncDecoder.Decode);
            AddEncoder<MoveCommand>(Opcode.BeginAction, (command, packet) =>
                MoveEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<CastSkillCommand>(Opcode.BeginAction, (command, packet) =>
                CastSkillEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<CastSkillOnGroundCommand>(Opcode.BeginAction, (command, packet) =>
                CastSkillEncoder.Encode(command, IssuePacketId(), packet));
            AddDecoder(Opcode.SkillBagSync, SkillBagSyncDecoder.Decode);
            AddDecoder(Opcode.SkillStateSync, SkillStateSyncDecoder.Decode);
            AddEncoder<UpgradeSkillCommand>(Opcode.SkillUpgrade, UpgradeSkillEncoder.Encode);
            AddEncoder<SpendStatPointCommand>(Opcode.AttributeReassign, SpendStatPointEncoder.Encode);
            AddEncoder<SetHotbarSlotCommand>(Opcode.BeginAction, (command, packet) =>
                SetHotbarSlotEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<StopMoveCommand>(Opcode.EndAction, StopMoveEncoder.Encode);
            AddEncoder<TriggerSceneEventCommand>(Opcode.BeginAction, (command, packet) =>
                TriggerSceneEventEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<PickUpItemCommand>(Opcode.BeginAction, (command, packet) =>
                PickUpItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<RestCommand>(Opcode.BeginAction, (command, packet) =>
                RestEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<PostureCommand>(Opcode.BeginAction, (command, packet) =>
                PostureEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<RemoveSkillStateCommand>(Opcode.BeginAction, (command, packet) =>
                RemoveSkillStateEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<RequestDropRateCommand>(Opcode.RequestDropRate, RequestDropRateEncoder.Encode);
            AddDecoder(Opcode.RequestDropRateReply, DropRateDecoder.Decode);
            AddEncoder<RequestExperienceRateCommand>(Opcode.RequestExperienceRate,
                RequestExperienceRateEncoder.Encode);
            AddDecoder(Opcode.RequestExperienceRateReply, ExperienceRateDecoder.Decode);
            AddDecoder(Opcode.FailedAction, FailedActionDecoder.Decode);
            AddDecoder(Opcode.PreMoveTime, PreMoveTimeDecoder.Decode);
            AddDecoder(Opcode.ItemUseNotice, ItemUseDecoder.Decode);
            AddDecoder(Opcode.CharacterEffectNotice, CharacterEffectDecoder.Decode);
            AddDecoder(Opcode.QueryRelive, QueryReliveDecoder.Decode);
            AddEncoder<ChooseRespawnCommand>(Opcode.DieReturn, DieReturnEncoder.Encode);
            AddEncoder<TriggerEntityEventCommand>(Opcode.EntityEvent, TriggerEntityEventEncoder.Encode);
            AddDecoder(Opcode.BerthList, BerthListDecoder.Decode);
            AddEncoder<LaunchShipCommand>(Opcode.BoatLaunch, LaunchShipEncoder.Encode);
            AddEncoder<SelectDockShipCommand>(Opcode.BoatSelect, SelectDockShipEncoder.Encode);
            AddEncoder<RequestShipInfoCommand>(Opcode.BoatInfoRequest, RequestShipInfoEncoder.Encode);
            AddDecoder(Opcode.BoatInfo, ShipInfoDecoder.Decode);
            AddDecoder(Opcode.BoatCreateInfo, ShipBuildDecoder.DecodeStarted);
            AddDecoder(Opcode.BoatUpdateInfo, ShipBuildDecoder.DecodeChanged);
            AddEncoder<ChangeShipBuildCommand>(Opcode.BoatPartUpdate, ChangeShipBuildEncoder.Encode);
            AddEncoder<BuildShipCommand>(Opcode.BoatCreate, BuildShipEncoder.Encode);
            AddEncoder<CancelShipBuildCommand>(Opcode.BoatCancel, CancelShipBuildEncoder.Encode);
            AddDecoder(Opcode.AddItemCharacter, ShipStateListDecoder.Decode);
            AddEncoder<SyncTemporaryBagCommand>(Opcode.TemporaryKitbagSync, SyncTemporaryBagEncoder.Encode);
            AddDecoder(Opcode.TemporaryKitbagSyncReply, TemporaryBagSyncDecoder.Decode);
            AddEncoder<LockBagCommand>(Opcode.KitbagLock, LockBagEncoder.Encode);
            AddEncoder<UnlockBagCommand>(Opcode.KitbagUnlock, UnlockBagEncoder.Encode);
            AddDecoder(Opcode.KitbagLockState, BagLockDecoder.Decode);
            AddDecoder(Opcode.KitbagCapacity, BagCapacityDecoder.Decode);
            AddEncoder<MoveBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                MoveBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<EquipBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                EquipBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<UseBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                UseBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<UnequipItemCommand>(Opcode.BeginAction, (command, packet) =>
                UnequipItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<TakeTemporaryBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                TakeTemporaryBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<MoveBankItemCommand>(Opcode.BeginAction, (command, packet) =>
                MoveBankItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<CloseBankCommand>(Opcode.BeginAction, (command, packet) =>
                CloseBankEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<ThrowBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                ThrowBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<DeleteBagItemCommand>(Opcode.BeginAction, (command, packet) =>
                DeleteBagItemEncoder.Encode(command, IssuePacketId(), packet));
            AddDecoder(Opcode.PartyInvite, PartyInviteDecoder.Decode);
            AddDecoder(Opcode.PartyInviteCancel, PartyInviteCancelDecoder.Decode);
            AddDecoder(Opcode.PartyRefresh, PartyRefreshDecoder.Decode);
            AddDecoder(Opcode.PartyMemberVitals, PartyMemberVitalsDecoder.Decode);
            AddDecoder(Opcode.PartyLeaderNotice, PartyLeaderNoticeDecoder.Decode);
            AddEncoder<AcceptInviteCommand>(Opcode.PartyAccept, AcceptInviteEncoder.Encode);
            AddEncoder<DeclineInviteCommand>(Opcode.PartyRefuse, DeclineInviteEncoder.Encode);
            AddEncoder<InviteToPartyCommand>(Opcode.PartyInviteRequest, InviteToPartyEncoder.Encode);
            AddEncoder<LeavePartyCommand>(Opcode.PartyLeave, LeavePartyEncoder.Encode);
            AddEncoder<KickPartyMemberCommand>(Opcode.PartyKick, KickPartyMemberEncoder.Encode);
            AddEncoder<FightAskCommand>(Opcode.TeamFightAsk, FightAskEncoder.Encode);
            AddDecoder(Opcode.TeamFightAskNotice, FightInviteDecoder.Decode);
            AddEncoder<FightAnswerCommand>(Opcode.TeamFightAnswer, FightAnswerEncoder.Encode);
            AddDecoder(Opcode.BeginItemRepair, ItemRepairStartDecoder.Decode);
            AddEncoder<RepairBagItemCommand>(Opcode.ItemRepairAsk, RepairItemEncoder.Encode);
            AddEncoder<RepairEquippedItemCommand>(Opcode.ItemRepairAsk, RepairItemEncoder.Encode);
            AddDecoder(Opcode.ItemRepairAskNotice, ItemRepairAskDecoder.Decode);
            AddEncoder<AnswerItemRepairCommand>(Opcode.ItemRepairAnswer, AnswerItemRepairEncoder.Encode);
            AddEncoder<SendLocalMessageCommand>(Opcode.Say, SendLocalMessageEncoder.Encode);
            AddDecoder(Opcode.SayNotice, SayNoticeDecoder.Decode);
            AddEncoder<SendPrivateMessageCommand>(Opcode.PrivateSay, SendPrivateMessageEncoder.Encode);
            AddDecoder(Opcode.PrivateSayNotice, PrivateSayNoticeDecoder.Decode);
            AddEncoder<SendPartyMessageCommand>(Opcode.PartySay, SendPartyMessageEncoder.Encode);
            AddDecoder(Opcode.PartySayNotice, PartySayNoticeDecoder.Decode);
            AddEncoder<SendGuildMessageCommand>(Opcode.GuildSay, SendGuildMessageEncoder.Encode);
            AddDecoder(Opcode.GuildSayNotice, GuildSayNoticeDecoder.Decode);
            AddEncoder<SendWorldMessageCommand>(Opcode.WorldSay, SendWorldMessageEncoder.Encode);
            AddDecoder(Opcode.WorldSayNotice, WorldSayNoticeDecoder.Decode);
            AddEncoder<SendTradeMessageCommand>(Opcode.TradeSay, SendTradeMessageEncoder.Encode);
            AddDecoder(Opcode.TradeSayNotice, TradeSayNoticeDecoder.Decode);
            AddEncoder<RequestTradeCommand>(Opcode.CharacterTradeRequest, RequestTradeEncoder.Encode);
            AddEncoder<AcceptTradeCommand>(Opcode.CharacterTradeAccept, AcceptTradeEncoder.Encode);
            AddEncoder<CancelTradeCommand>(Opcode.CharacterTradeCancel, CancelTradeEncoder.Encode);
            AddEncoder<PutTradeItemCommand>(Opcode.CharacterTradeItem, PutTradeItemEncoder.Encode);
            AddEncoder<TakeTradeItemCommand>(Opcode.CharacterTradeItem, TakeTradeItemEncoder.Encode);
            AddEncoder<SetTradeGoldCommand>(Opcode.CharacterTradeMoney, SetTradeGoldEncoder.Encode);
            AddEncoder<LockTradeCommand>(Opcode.CharacterTradeValidateData, LockTradeEncoder.Encode);
            AddEncoder<ConfirmTradeCommand>(Opcode.CharacterTradeValidate, ConfirmTradeEncoder.Encode);
            AddDecoder(Opcode.CharacterTrade, TradeDecoder.Decode);
            AddEncoder<SetUpStallCommand>(Opcode.StallAllData, SetUpStallEncoder.Encode);
            AddEncoder<ViewStallCommand>(Opcode.StallOpen, ViewStallEncoder.Encode);
            AddEncoder<BuyStallItemCommand>(Opcode.StallBuy, BuyStallItemEncoder.Encode);
            AddEncoder<CloseStallCommand>(Opcode.StallClose, CloseStallEncoder.Encode);
            AddDecoder(Opcode.StallAllDataNotice, StallDecoder.DecodeAllData);
            AddDecoder(Opcode.StallDeleteGoods, StallDecoder.DecodeDeleteGoods);
            AddDecoder(Opcode.StallCloseNotice, StallDecoder.DecodeClose);
            AddDecoder(Opcode.StallStart, StallDecoder.DecodeStart);
            AddDecoder(Opcode.StallName, StallDecoder.DecodeName);
            AddEncoder<StartOfflineModeCommand>(Opcode.OfflineMode, StartOfflineModeEncoder.Encode);
            AddDecoder(Opcode.GateDisconnect, GateDisconnectDecoder.Decode);
            AddDecoder(Opcode.BeginItemForge, ForgeOpenDecoder.For(ForgeKind.Forge));
            AddDecoder(Opcode.BeginItemMilling, ForgeOpenDecoder.For(ForgeKind.Socket));
            AddDecoder(Opcode.BeginItemUnite, ForgeOpenDecoder.For(ForgeKind.Combine));
            AddDecoder(Opcode.BeginItemUpgrade, ForgeOpenDecoder.For(ForgeKind.Effectiveness));
            AddDecoder(Opcode.BeginItemPurify, ForgeOpenDecoder.For(ForgeKind.EquipmentUpgrade));
            AddDecoder(Opcode.BeginGetStone, ForgeOpenDecoder.For(ForgeKind.GemExtraction));
            AddEncoder<SubmitForgeItemsCommand>(Opcode.ItemForgeAsk, SubmitForgeItemsEncoder.Encode);
            AddEncoder<CancelForgeCommand>(Opcode.ItemForgeAsk, SubmitForgeItemsEncoder.Encode);
            AddDecoder(Opcode.ItemForgeAskNotice, ForgeCostDecoder.Decode);
            AddEncoder<AnswerForgeCostCommand>(Opcode.ItemForgeAnswer, AnswerForgeCostEncoder.Encode);
            AddDecoder(Opcode.ItemForgeAnswerNotice, ForgeResultDecoder.Decode);
            AddDecoder(Opcode.BeginLifeSkill, CraftOpenDecoder.Decode);
            AddEncoder<StartCraftCommand>(Opcode.LifeSkillAnswer, CraftItemsEncoder.Encode);
            AddDecoder(Opcode.LifeSkillAnswerNotice, CraftRunDecoder.Decode);
            AddEncoder<FinishCraftCommand>(Opcode.LifeSkillAsk, CraftItemsEncoder.Encode);
            AddDecoder(Opcode.LifeSkillAskNotice, CraftResultDecoder.Decode);
            AddEncoder<UnlockCraftCommand>(Opcode.ItemForgeCanAction, UnlockCraftEncoder.Encode);
            AddEncoder<OpenNpcDialogCommand>(Opcode.RequestTalk, OpenNpcDialogEncoder.Encode);
            AddEncoder<SelectNpcDialogOptionCommand>(Opcode.RequestTalk, SelectNpcDialogOptionEncoder.Encode);
            AddDecoder(Opcode.TalkPage, TalkPageDecoder.Decode);
            AddDecoder(Opcode.FunctionPage, FunctionPageDecoder.Decode);
            AddDecoder(Opcode.CloseTalk, CloseTalkDecoder.Decode);
            AddDecoder(Opcode.TradePage, TradePageDecoder.Decode);
            AddEncoder<BuyShopItemCommand>(Opcode.RequestTrade, BuyShopItemEncoder.Encode);
            AddEncoder<SellBagItemCommand>(Opcode.RequestTrade, SellBagItemEncoder.Encode);
            AddDecoder(Opcode.TradeData, SeaTradeDecoder.DecodeItem);
            AddDecoder(Opcode.TradeAllData, SeaTradeDecoder.DecodeAll);
            AddEncoder<SelectTradeShipCommand>(Opcode.RequestTrade, SelectTradeShipEncoder.Encode);
            AddEncoder<BuySeaTradeItemCommand>(Opcode.RequestTrade, BuySeaTradeItemEncoder.Encode);
            AddEncoder<SellCargoItemCommand>(Opcode.RequestTrade, SellCargoItemEncoder.Encode);
            AddDecoder(Opcode.BlackMarketExchangeData, BlackMarketDecoder.DecodeOpened);
            AddDecoder(Opcode.ExchangeData, BlackMarketDecoder.DecodeOpenedWithoutTimeValues);
            AddDecoder(Opcode.BlackMarketExchangeUpdate, BlackMarketDecoder.DecodeChanged);
            AddDecoder(Opcode.BlackMarketExchangeAnswer, BlackMarketDecoder.DecodeAnswer);
            AddEncoder<ExchangeBlackMarketItemsCommand>(Opcode.RequestTrade, ExchangeBlackMarketItemsEncoder.Encode);
            AddEncoder<SelectNpcDialogQuestCommand>(Opcode.RequestTalk, SelectNpcDialogQuestEncoder.Encode);
            AddEncoder<AcceptQuestCommand>(Opcode.RequestTalk, AcceptQuestEncoder.Encode);
            AddEncoder<CompleteQuestCommand>(Opcode.RequestTalk, CompleteQuestEncoder.Encode);
            AddDecoder(Opcode.MissionPage, QuestPageDecoder.Decode);
            AddEncoder<SyncQuestLogCommand>(Opcode.MissionLogRequest, SyncQuestLogEncoder.Encode);
            AddEncoder<SyncQuestDetailsCommand>(Opcode.MissionLogInfoRequest, SyncQuestDetailsEncoder.Encode);
            AddEncoder<AbandonQuestCommand>(Opcode.MissionLogClearRequest, AbandonQuestEncoder.Encode);
            AddDecoder(Opcode.MissionLog, QuestLogDecoder.Decode);
            AddDecoder(Opcode.MissionLogInfo, QuestDetailsDecoder.Decode);
            AddDecoder(Opcode.MissionLogChange, QuestLogChangeDecoder.Decode);
            AddDecoder(Opcode.MissionLogClear, QuestLogClearDecoder.Decode);
            AddDecoder(Opcode.MissionLogAdd, QuestLogAddDecoder.Decode);
            AddDecoder(Opcode.TriggerAction, TriggerActionDecoder.Decode);
            AddDecoder(Opcode.NpcStateChange, NpcStateChangeDecoder.Decode);
            AddDecoder(Opcode.SystemInfo, SystemInfoDecoder.Decode);
            AddDecoder(Opcode.ScreenNotice, ScreenNoticeDecoder.Decode);
            AddDecoder(Opcode.GuildNotice, GuildNoticeDecoder.Decode);
            AddDecoder(Opcode.Broadcast, BroadcastDecoder.Decode);
            AddDecoder(Opcode.ScrollText, ScrollTextDecoder.Decode);
            AddDecoder(Opcode.PopupNotice, PopupNoticeDecoder.Decode);
            AddDecoder(Opcode.GuildInfo, GuildInfoDecoder.Decode);
            AddDecoder(Opcode.GuildMembers, GuildMemberDecoder.Decode);
            AddDecoder(Opcode.GuildMemberPermission, GuildMemberPermissionDecoder.Decode);
            AddEncoder<ListGuildApplicantsCommand>(Opcode.GuildApplicantsRequest, ListGuildApplicantsEncoder.Encode);
            AddDecoder(Opcode.GuildApplicants, GuildApplicantsDecoder.Decode);
            AddDecoder(Opcode.GuildCreateAskNotice, GuildCreateAskDecoder.Decode);
            AddEncoder<CreateGuildCommand>(Opcode.GuildCreateAnswer, GuildCreateAnswerEncoder.EncodeCreate);
            AddEncoder<CancelGuildCreateCommand>(Opcode.GuildCreateAnswer, GuildCreateAnswerEncoder.EncodeCancel);
            AddDecoder(Opcode.GuildList, GuildListDecoder.Decode);
            AddEncoder<ApplyToGuildCommand>(Opcode.GuildApply, ApplyToGuildEncoder.Encode);
            AddDecoder(Opcode.GuildApplyConfirmAskNotice, GuildApplyConfirmAskDecoder.Decode);
            AddEncoder<ConfirmGuildApplicationCommand>(Opcode.GuildApplyConfirmAnswer,
                GuildApplyConfirmAnswerEncoder.EncodeConfirm);
            AddEncoder<CancelGuildApplicationCommand>(Opcode.GuildApplyConfirmAnswer,
                GuildApplyConfirmAnswerEncoder.EncodeCancel);
            AddEncoder<ApproveGuildApplicantCommand>(Opcode.GuildApprove, ApproveGuildApplicantEncoder.Encode);
            AddEncoder<RejectGuildApplicantCommand>(Opcode.GuildReject, RejectGuildApplicantEncoder.Encode);
            AddEncoder<KickGuildMemberCommand>(Opcode.GuildKick, KickGuildMemberEncoder.Encode);
            AddDecoder(Opcode.GuildKickNotice, GuildKickDecoder.Decode);
            AddEncoder<LeaveGuildCommand>(Opcode.GuildLeave, LeaveGuildEncoder.Encode);
            AddDecoder(Opcode.GuildLeaveNotice, GuildLeaveDecoder.Decode);
            AddEncoder<DisbandGuildCommand>(Opcode.GuildDisband, DisbandGuildEncoder.Encode);
            AddEncoder<ChangeGuildMottoCommand>(Opcode.GuildMotto, ChangeGuildMottoEncoder.Encode);
            AddEncoder<ChangeGuildPermissionCommand>(Opcode.GuildPermission, ChangeGuildPermissionEncoder.Encode);
            AddEncoder<MoveVaultItemCommand>(Opcode.GuildBank, MoveVaultItemEncoder.Encode);
            AddEncoder<DepositVaultGoldCommand>(Opcode.GuildBank, VaultGoldEncoder.EncodeDeposit);
            AddEncoder<WithdrawVaultGoldCommand>(Opcode.GuildBank, VaultGoldEncoder.EncodeWithdrawal);
            AddDecoder(Opcode.GuildBankGoldNotice, VaultGoldDecoder.Decode);
            AddEncoder<RequestVaultCommand>(Opcode.BeginAction, (command, packet) =>
                RequestVaultEncoder.Encode(command, IssuePacketId(), packet));
            AddEncoder<RequestVaultLogCommand>(Opcode.BeginAction, (command, packet) =>
                VaultLogEncoder.EncodeLogRequest(command, IssuePacketId(), packet));
            AddEncoder<RequestVaultLogPageCommand>(Opcode.BeginAction, (command, packet) =>
                VaultLogEncoder.EncodePageRequest(command, IssuePacketId(), packet));
            AddDecoder(Opcode.GuildChallengeList, GuildWarRanksDecoder.Decode);
            AddEncoder<ChallengeGuildWarRankCommand>(Opcode.GuildChallenge, ChallengeGuildWarRankEncoder.Encode);
            AddEncoder<ClaimGuildWarRankCommand>(Opcode.GuildRankClaim, ClaimGuildWarRankEncoder.Encode);
            AddDecoder(Opcode.GmInfo, GmInfoDecoder.Decode);
        }
    }
}
