using System.Collections.Generic;
using Top.Client.Features.Chat;
using Top.Client.Features.Ships;
using Top.Client.Features.Blacksmith;
using Top.Client.Features.Craft;
using Top.Client.Features.Characters;
using Top.Client.Features.Characters.Info;
using Top.Client.Features.Characters.Movement;
using Top.Client.Features.Combat;
using Top.Client.Features.GroundItems;
using Top.Client.Features.Guild;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Bag;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.Lobby.Create;
using Top.Client.Features.Lobby.Create.Widgets;
using Top.Client.Features.Lobby.Select;
using Top.Client.Features.Lobby.Select.Widgets;
using Top.Client.Features.MainMenu;
using Top.Client.Features.Maps.Views;
using Top.Client.Features.NpcShop;
using Top.Client.Features.Hud;
using Top.Client.Features.MainMenu.Lists;
using Top.Client.Features.MainMenu.Menu;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.MainMenu.Servers.Widgets;
using Top.Client.Features.NpcDialogs;
using Top.Client.Features.Party;
using Top.Client.Features.Quests;
using Top.Client.Features.Repair;
using Top.Client.Features.Respawn;
using Top.Client.Features.SeaTrade;
using Top.Client.Features.Trade;
using Top.Client.Features.Hotbars;
using Top.Client.Features.Skills;
using Top.Client.Features.SkillStates;
using Top.Client.Features.Stall;
using Top.Client.Features.Storage;
using Top.Client.Features.World;
using Top.Client.Tools.Debug;
using Top.Client.Tools.Debug.Performance;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Fields;
using Top.Client.UI.Popups;
using Top.Client.UI.Theming;

namespace Top.Client.Core;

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
