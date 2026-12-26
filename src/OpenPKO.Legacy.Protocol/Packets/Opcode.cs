namespace OpenPKO.Legacy.Protocol.Packets
{
    public static class Opcode
    {
        private const ushort ToGame = 0;
        private const ushort ToClient = 500;
        private const ushort FromGroup = 5000;
        private const ushort ToGroup = 6000;
        private const ushort GateToClient = 7500;
        private const ushort RoleToGame = ToGame + 300;
        private const ushort RoleToClient = ToClient + 300;
        private const ushort CharacterToGame = ToGame + 430;
        private const ushort CharacterToClient = ToClient + 430;

        public const ushort ServerPublicKey = CharacterToClient + 13;
        public const ushort PrivateKey = RoleToGame + 55;

        public const ushort Login = CharacterToGame + 1;
        public const ushort LoginReply = CharacterToClient + 1;
        public const ushort Logout = CharacterToGame + 2;

        public const ushort BeginPlay = CharacterToGame + 3;
        public const ushort BeginPlayReply = CharacterToClient + 3;
        public const ushort EndPlay = CharacterToGame + 4;
        public const ushort EndPlayReply = CharacterToClient + 4;

        public const ushort CreateCharacter = CharacterToGame + 5;
        public const ushort CreateCharacterReply = CharacterToClient + 5;

        public const ushort DeleteCharacter = CharacterToGame + 6;
        public const ushort DeleteCharacterReply = CharacterToClient + 6;

        public const ushort CreateSecondPassword = RoleToGame + 46;
        public const ushort CreateSecondPasswordReply = CharacterToClient + 11;

        public const ushort ChangeSecondPassword = RoleToGame + 47;
        public const ushort ChangeSecondPasswordReply = CharacterToClient + 12;

        public const ushort EnterMap = ToClient + 16;
        public const ushort CharacterBeginSee = ToClient + 4;
        public const ushort CharacterEndSee = ToClient + 5;
        public const ushort ItemBeginSee = ToClient + 6;
        public const ushort ItemEndSee = ToClient + 7;
        public const ushort AreaStateBeginSee = ToClient + 22;
        public const ushort AreaStateEndSee = ToClient + 23;
        public const ushort SideInfo = ToClient + 42;

        public const ushort BeginAction = ToGame + 6;
        public const ushort EndAction = ToGame + 7;
        public const ushort NotiAction = ToClient + 8;
        public const ushort AttributeSync = ToClient + 9;
        public const ushort SkillBagSync = ToClient + 10;
        public const ushort SkillStateSync = ToClient + 11;
        public const ushort FailedAction = ToClient + 20;
        public const ushort PreMoveTime = ToClient + 36;
        public const ushort ItemUseNotice = ToClient + 50;
        public const ushort CharacterEffectNotice = ToClient + 93;
        public const ushort AttributeReassign = ToGame + 8;
        public const ushort DieReturn = ToGame + 10;
        public const ushort SkillUpgrade = ToGame + 11;
        public const ushort QueryRelive = ToClient + 35;
        public const ushort EntityEvent = RoleToGame + 45;

        public const ushort BoatLaunch = RoleToGame + 41;
        public const ushort BoatSelect = RoleToGame + 43;
        public const ushort BerthList = RoleToClient + 41;

        public const ushort BoatCreate = RoleToGame + 38;
        public const ushort BoatPartUpdate = RoleToGame + 39;
        public const ushort BoatCancel = RoleToGame + 40;
        public const ushort BoatCreateInfo = RoleToClient + 38;
        public const ushort BoatUpdateInfo = RoleToClient + 39;

        public const ushort BoatInfoRequest = RoleToGame + 44;
        public const ushort BoatInfo = RoleToClient + 45;

        public const ushort AddItemCharacter = ToClient + 32;

        public const ushort KitbagCapacity = ToClient + 51;

        public const ushort KitbagLock = ToGame + 31;
        public const ushort KitbagUnlock = ToGame + 32;
        public const ushort KitbagLockState = ToClient + 53;

        public const ushort TemporaryKitbagSync = ToGame + 35;
        public const ushort TemporaryKitbagSyncReply = ToClient + 54;

        public const ushort Ping = ToClient + 15;
        public const ushort PingReply = ToGame + 15;
        public const ushort CheckPing = ToClient + 37;
        public const ushort CheckPingReply = ToGame + 17;
        public const ushort GroupPing = FromGroup + 22;
        public const ushort GroupPingReply = ToGroup + 22;

        public const ushort PartyInvite = FromGroup + 1;
        public const ushort PartyRefresh = FromGroup + 2;
        public const ushort PartyInviteCancel = FromGroup + 3;
        public const ushort PartyMemberVitals = ToClient + 19;
        public const ushort PartyLeaderNotice = ToClient + 24;
        public const ushort PartyInviteRequest = ToGroup + 1;
        public const ushort PartyAccept = ToGroup + 2;
        public const ushort PartyRefuse = ToGroup + 3;
        public const ushort PartyLeave = ToGroup + 4;
        public const ushort PartyKick = ToGroup + 5;

        public const ushort TeamFightAsk = ToGame + 21;
        public const ushort TeamFightAnswer = ToGame + 22;
        public const ushort TeamFightAskNotice = ToClient + 43;

        public const ushort ItemRepairAsk = ToGame + 23;
        public const ushort ItemRepairAnswer = ToGame + 24;
        public const ushort ItemRepairAskNotice = ToClient + 44;
        public const ushort BeginItemRepair = ToClient + 46;

        public const ushort CharacterTradeRequest = RoleToGame + 12;
        public const ushort CharacterTradeAccept = RoleToGame + 13;
        public const ushort CharacterTradeCancel = RoleToGame + 15;
        public const ushort CharacterTradeItem = RoleToGame + 16;
        public const ushort CharacterTradeValidateData = RoleToGame + 17;
        public const ushort CharacterTradeValidate = RoleToGame + 18;
        public const ushort CharacterTradeMoney = RoleToGame + 19;
        public const ushort CharacterTrade = RoleToClient + 11;

        public const ushort StallAllData = RoleToGame + 30;
        public const ushort StallOpen = RoleToGame + 31;
        public const ushort StallBuy = RoleToGame + 32;
        public const ushort StallClose = RoleToGame + 33;
        public const ushort StallAllDataNotice = RoleToClient + 54;
        public const ushort StallDeleteGoods = RoleToClient + 56;
        public const ushort StallCloseNotice = RoleToClient + 57;
        public const ushort StallStart = RoleToClient + 58;
        public const ushort StallName = RoleToClient + 59;
        public const ushort OfflineMode = RoleToGame + 58;
        public const ushort GateDisconnect = GateToClient + 2;

        public const ushort ItemForgeAsk = ToGame + 25;
        public const ushort ItemForgeAnswer = ToGame + 26;
        public const ushort ItemForgeAskNotice = ToClient + 48;
        public const ushort ItemForgeAnswerNotice = ToClient + 49;
        public const ushort BeginItemUpgrade = RoleToClient + 34;
        public const ushort BeginItemForge = RoleToClient + 35;
        public const ushort BeginItemUnite = RoleToClient + 36;
        public const ushort BeginItemMilling = RoleToClient + 37;
        public const ushort BeginItemPurify = RoleToClient + 49;
        public const ushort BeginGetStone = RoleToClient + 72;
        public const ushort ItemForgeCanAction = ToGame + 29;

        public const ushort LifeSkillAnswer = ToGame + 80;
        public const ushort LifeSkillAsk = ToGame + 81;
        public const ushort BeginLifeSkill = ToClient + 100;
        public const ushort LifeSkillAnswerNotice = ToClient + 101;
        public const ushort LifeSkillAskNotice = ToClient + 102;

        public const ushort RequestDropRate = RoleToGame + 56;
        public const ushort RequestDropRateReply = ToClient + 123;
        public const ushort RequestExperienceRate = RoleToGame + 57;
        public const ushort RequestExperienceRateReply = ToClient + 124;

        public const ushort Say = ToGame + 1;
        public const ushort SayNotice = ToClient + 1;
        public const ushort TradeSay = ToGroup + 401;
        public const ushort TradeSayNotice = FromGroup + 401;
        public const ushort WorldSay = ToGroup + 402;
        public const ushort WorldSayNotice = FromGroup + 402;
        public const ushort PrivateSay = ToGroup + 403;
        public const ushort PrivateSayNotice = FromGroup + 403;
        public const ushort PartySay = ToGroup + 404;
        public const ushort PartySayNotice = FromGroup + 404;
        public const ushort GuildSay = ToGroup + 405;
        public const ushort GuildSayNotice = FromGroup + 405;
        public const ushort SystemInfo = ToClient + 17;
        public const ushort ScreenNotice = RoleToClient + 60;
        public const ushort GuildNotice = FromGroup + 417;
        public const ushort Broadcast = FromGroup + 400;
        public const ushort ScrollText = FromGroup + 411;
        public const ushort PopupNotice = ToClient + 68;

        public const ushort GuildInfo = ToClient + 413;
        public const ushort GuildCreateAskNotice = ToClient + 401;
        public const ushort GuildCreateAnswer = ToGame + 401;
        public const ushort GuildList = ToClient + 402;
        public const ushort GuildApply = ToGame + 402;
        public const ushort GuildApplyConfirmAskNotice = ToClient + 403;
        public const ushort GuildApplyConfirmAnswer = ToGame + 403;
        public const ushort GuildApplicantsRequest = ToGame + 404;
        public const ushort GuildApplicants = ToClient + 404;
        public const ushort GuildApprove = ToGame + 405;
        public const ushort GuildReject = ToGame + 406;
        public const ushort GuildKick = ToGame + 407;
        public const ushort GuildLeave = ToGame + 408;
        public const ushort GuildDisband = ToGame + 409;
        public const ushort GuildMotto = ToGame + 410;
        public const ushort GuildPermission = ToGame + 413;
        public const ushort GuildChallengeList = ToClient + 405;
        public const ushort GuildChallenge = ToGame + 411;
        public const ushort GuildRankClaim = ToGame + 412;
        public const ushort GuildBank = ToGroup + 414;
        public const ushort GuildBankGoldNotice = ToClient + 393;
        public const ushort GuildLeaveNotice = ToClient + 411;
        public const ushort GuildKickNotice = ToClient + 412;
        public const ushort GuildMembers = FromGroup + 30;
        public const ushort GuildMemberPermission = FromGroup + 31;

        public const ushort GmInfo = FromGroup + 32;

        public const ushort RequestTalk = RoleToGame + 1;
        public const ushort TalkPage = RoleToClient + 1;
        public const ushort FunctionPage = RoleToClient + 2;
        public const ushort CloseTalk = RoleToClient + 3;

        public const ushort RequestTrade = RoleToGame + 8;
        public const ushort TradePage = RoleToClient + 5;
        public const ushort TradeData = RoleToClient + 7;
        public const ushort TradeAllData = RoleToClient + 8;

        public const ushort BlackMarketExchangeData = ToClient + 71;
        public const ushort BlackMarketExchangeAnswer = ToClient + 72;
        public const ushort BlackMarketExchangeUpdate = ToClient + 73;
        public const ushort ExchangeData = ToClient + 75;

        public const ushort MissionLogRequest = RoleToGame + 25;
        public const ushort MissionLogInfoRequest = RoleToGame + 26;
        public const ushort MissionLogClearRequest = RoleToGame + 27;
        public const ushort NpcStateChange = RoleToClient + 25;
        public const ushort TriggerAction = RoleToClient + 26;
        public const ushort MissionPage = RoleToClient + 27;
        public const ushort MissionLog = RoleToClient + 28;
        public const ushort MissionLogInfo = RoleToClient + 29;
        public const ushort MissionLogChange = RoleToClient + 30;
        public const ushort MissionLogClear = RoleToClient + 31;
        public const ushort MissionLogAdd = RoleToClient + 32;
    }
}
