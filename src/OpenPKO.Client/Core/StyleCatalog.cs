using System.Collections.Generic;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Features.Ships;
using OpenPKO.Client.Features.Blacksmith;
using OpenPKO.Client.Features.Craft;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Features.Characters.Info;
using OpenPKO.Client.Features.Characters.Movement;
using OpenPKO.Client.Features.Combat;
using OpenPKO.Client.Features.GroundItems;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Bag;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Lobby.Create;
using OpenPKO.Client.Features.Lobby.Create.Widgets;
using OpenPKO.Client.Features.Lobby.Select;
using OpenPKO.Client.Features.Lobby.Select.Widgets;
using OpenPKO.Client.Features.MainMenu;
using OpenPKO.Client.Features.MainMenu.Changelog;
using OpenPKO.Client.Features.Maps.Views;
using OpenPKO.Client.Features.NpcShop;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.MainMenu.Lists;
using OpenPKO.Client.Features.MainMenu.Menu;
using OpenPKO.Client.Features.MainMenu.Servers;
using OpenPKO.Client.Features.MainMenu.Servers.Widgets;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Features.Party;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Features.Repair;
using OpenPKO.Client.Features.Respawn;
using OpenPKO.Client.Features.SeaTrade;
using OpenPKO.Client.Features.Trade;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Features.SkillStates;
using OpenPKO.Client.Features.Stall;
using OpenPKO.Client.Features.Storage;
using OpenPKO.Client.Features.World;
using OpenPKO.Client.Tools.Debug;
using OpenPKO.Client.Tools.Debug.Performance;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Buttons;
using OpenPKO.Client.UI.Fields;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Client.UI.Theming;

namespace OpenPKO.Client.Core;

public static class StyleCatalog
{
    public static readonly IReadOnlyList<StyleBuilder> Builders =
    [
        BaseControlStyle.Build,
        CheckBoxStyle.Build,
        SliderStyle.Build,
        IconStyle.Build,
        ButtonStyle.Build,
        PressablePanelStyle.Build,
        IconCaptionButtonStyle.Build,
        IconButtonStyle.Build,
        SceneMenuItemStyle.Build,
        SceneActionStyle.Build,
        SceneFieldStyle.Build,
        CodeFieldStyle.Build,
        DropdownStyle.Build,
        ListActionRowStyle.Build,
        RowIconButtonStyle.Build,
        ListRowStyle.Build,
        InlineConfirmationStyle.Build,
        FadingListStyle.Build,
        SceneSearchFieldStyle.Build,
        HudTextStyle.Build,
        HudTipStyle.Build,
        HudFrameBackgroundStyle.Build,
        HudBarStyle.Build,
        BossPanelStyle.Build,
        PortraitRingStyle.Build,
        LevelHexagonStyle.Build,
        FairyOrbStyle.Build,
        InviteCardStyle.Build,
        SectionHeaderStyle.Build,
        ChoiceRowStyle.Build,
        QuestRowStyle.Build,
        QuestTextStyle.Build,
        NpcDialogWindowStyle.Build,
        ObjectiveListStyle.Build,
        QuestDetailsStyle.Build,
        RewardRowStyle.Build,
        QuestCardStyle.Build,
        WindowStyle.Build,
        PopupStyle.Build,
        SceneTextStyle.Build,
        LogoStyle.Build,
        ContinueButtonStyle.Build,
        VersionButtonStyle.Build,
        ChangelogStyle.Build,
        ServerFormStyle.Build,
        ServerLineStyle.Build,
        CharacterSelectStyle.Build,
        StandNameplateStyle.Build,
        CharacterCreationStyle.Build,
        RoundIconButtonStyle.Build,
        StepperStyle.Build,
        ClassTreeStyle.Build,
        CityAreaStyle.Build,
        CharacterDescriptionRowStyle.Build,
        CharacterAreaStyle.Build,
        NameplateStyle.Build,
        GroundItemStyle.Build,
        InventoryWindowStyle.Build,
        NpcShopWindowStyle.Build,
        NpcShopTradeBoxStyle.Build,
        RepairConfirmPopupStyle.Build,
        SeaTradeWindowStyle.Build,
        StallWindowStyle.Build,
        StallSignStyle.Build,
        StorageGridStyle.Build,
        BlacksmithSlotStyle.Build,
        BlacksmithWindowStyle.Build,
        CraftWindowStyle.Build,
        CraftGamePanelStyle.Build,
        ManufacturingGameStyle.Build,
        CookingGameStyle.Build,
        CraftingGameStyle.Build,
        AnalyzeGameStyle.Build,
        TradeWindowStyle.Build,
        BagUnlockFormStyle.Build,
        DeathWindowStyle.Build,
        LaunchListStyle.Build,
        ShipInfoStyle.Build,
        CharacterInfoStyle.Build,
        ShipBuildStyle.Build,
        ItemCellStyle.Build,
        SkillIconCellStyle.Build,
        SkillUpgradeButtonStyle.Build,
        SkillRowStyle.Build,
        AreaMarkerStyle.Build,
        HotbarSlotCellStyle.Build,
        HotbarViewStyle.Build,
        WindowBarStyle.Build,
        ItemTooltipStyle.Build,
        BusyIndicatorStyle.Build,
        ToastStyle.Build,
        ChatPanelStyle.Build,
        SpeechBubbleStyle.Build,
        ScrollLineStyle.Build,
        BroadcastBoxStyle.Build,
        TooltipStyle.Build,
        ToggleFrameStyle.Build,
        StateIconStyle.Build,
        LoadingScreenStyle.Build,
        ZoneLineStyle.Build,
        ZoneBannerStyle.Build,
        ScreenTextStyle.Build,
        MinimapStyle.Build,
        MapWindowStyle.Build,
        NpcListWindowStyle.Build,
        NpcListRowStyle.Build,
        GuildWindowStyle.Build,
        VaultLogStyle.Build,
        MonsterInfoWindowStyle.Build,
        PlayerMenuStyle.Build,
        FightInviteWindowStyle.Build,
        MapMarkerStyle.Build,
        AttackSignStyle.Build,
        FollowRingStyle.Build,
        SkillRangeIndicatorStyle.Build,
        GameMenuStyle.Build,
        FpsLabelStyle.Build,
        DebugWindowStyle.Build
    ];
}
