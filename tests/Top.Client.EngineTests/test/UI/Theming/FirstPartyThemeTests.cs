using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using Top.Client.Core;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Bag;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.Lobby.Select;
using Top.Client.Features.Lobby.Select.Widgets;
using Top.Client.Features.MainMenu;
using Top.Client.Features.MainMenu.Lists;
using Top.Client.Features.MainMenu.Menu;
using Top.Client.Features.MainMenu.Servers;
using Top.Client.Features.MainMenu.Servers.Widgets;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Fields;
using Top.Client.UI.Popups;
using Top.Client.UI.Theming;
using static GdUnit4.Assertions;

namespace Top.Client.EngineTests.Test.UI.Theming;

[TestSuite]
[RequireGodotRuntime]
public partial class FirstPartyThemeTests
{
    private static readonly string[] ClientFolders = ["Core", "Features", "Rendering", "Tools", "UI"];

    private const string LegacyThemePath = "res://UI/Assets/Default.tres";

    private static readonly string[] MigratedScenes =
    [
        "res://UI/WindowFrame.tscn",
        "res://UI/Popups/PopupBase.tscn",
        "res://UI/Popups/ConfirmPopup.tscn",
        "res://UI/Popups/MessagePopup.tscn",
        "res://UI/Popups/QuantityPopup.tscn",
        "res://Features/MainMenu/Lists/ListActionRow.tscn",
        "res://UI/Buttons/IconCaptionButton.tscn",
        "res://UI/Buttons/SceneMenuItem.tscn",
        "res://Features/MainMenu/Lists/InlineConfirmation.tscn",
        "res://Features/MainMenu/Lists/FadingList.tscn",
        "res://Features/MainMenu/Lists/ConfirmListRow.tscn",
        "res://Features/MainMenu/Servers/Widgets/ServerRow.tscn",
        "res://Features/MainMenu/Accounts/AccountRow.tscn",
        "res://Features/World/GameMenu.tscn",
        "res://Features/MainMenu/MainMenuScene.tscn",
        "res://Features/MainMenu/StepBlock.tscn",
        "res://Features/MainMenu/StepPage.tscn",
        "res://Features/MainMenu/Menu/MainMenuScreen.tscn",
        "res://Features/MainMenu/Menu/ContinueButton.tscn",
        "res://Features/MainMenu/Login/LoginScreen.tscn",
        "res://Features/MainMenu/Accounts/AccountsScreen.tscn",
        "res://Features/MainMenu/Servers/ServersScreen.tscn",
        "res://Features/MainMenu/Servers/ServerForm.tscn",
        "res://Features/MainMenu/Servers/Widgets/ServerLine.tscn",
        "res://Features/Lobby/Select/CharacterSelectScreen.tscn",
        "res://Features/Lobby/Select/Forms/SecurityCodeForm.tscn",
        "res://Features/Lobby/Select/Forms/DeleteCharacterForm.tscn",
        "res://Features/Lobby/Select/Widgets/StandNameplate.tscn",
        "res://Features/Hud/HudScreen.tscn",
        "res://Features/Hud/PlayerFrame.tscn",
        "res://Features/Hud/PartyFrame.tscn",
        "res://Features/Hud/FairyFrame.tscn",
        "res://Features/Party/InviteCard.tscn",
        "res://Features/Inventory/ItemCell.tscn",
        "res://Features/Inventory/Tooltip/ItemTooltip.tscn",
        "res://Features/Inventory/Tooltip/ItemTooltipGroup.tscn",
        "res://Features/Inventory/Bag/InventoryWindow.tscn",
        "res://Features/Inventory/Bag/BagUnlockForm.tscn"
    ];

    private static readonly string[] MigratedTypes =
    [
        "Label", "Button", "CheckBox", "LineEdit", "VScrollBar", "PopupPanel", "ItemList", "FoldableContainer",
        "WindowPanel", "GameWindow", "TitleBar", "GameWindowTitleBar", "TitleLabel", "WindowText", "WindowCode",
        "ModalPopup", "ModalScrim", "Icon", "WindowAction", "WindowActionLocked", "WindowActionIcon",
        "WindowIconButton", "MenuItem", "MenuItemQuiet", "Diamond", "DiamondQuiet", "AddRow", "SceneAction",
        "SceneActionDanger", "RowIconButton", "RowIconButtonDanger", "SceneField", "SceneFieldCode", "SceneFieldLabel",
        "FilterField", "FilterIcon", "FilterClear", "WindowCodeField", "WindowMenu", "WindowMenuItem", "ListRow",
        "ListRowTitle", "ListRowMeta", "ListRowMetaMono", "ListRowDiamond", "InlineConfirm", "InlineConfirmText",
        "InlineConfirmDanger", "InlineConfirmKeep", "ListScrollBar", "ListHint", "SceneText", "SceneBackground",
        "SceneDim", "SceneError", "StepTitle", "StepSubtitle", "StepMessage", "StepLine", "StepLineMono",
        "VersionLabel", "WordmarkTitle", "WordmarkTitleSmall", "WordmarkCaption", "WordmarkCaptionSmall",
        "ContinueIcon", "ContinueCaption", "ContinueDetail", "FormPanel", "FormTitle", "FormField", "FormFieldMono",
        "FormFieldLabel", "ServerLine", "ServerLineServer", "ServerLineAddress", "ServerLineSeparator",
        "ServerLineDiamond", "HeaderAccount", "HeaderAction", "HeaderDivider", "HeaderIcon", "HeaderText",
        "Nameplate", "NameplateSelected", "NameplateFaded", "NameplateName", "NameplateMeta", "NameplateDiamond",
        "HudWorldText", "HudPlayerName", "HudPlayerNameDead", "HudPlayerJob", "HudPlayerHealth", "HudPlayerMaxHealth",
        "HudPlayerDead", "HudPartyName", "HudPartyNameDead", "HudPartyLevel", "HudPartyHealth", "HudPartyDead",
        "HudExperienceLabel", "HudLevel", "HudFairyLevel", "HudTip", "HudTipText", "HudTipKey",
        "HudFairyTipHeader", "HudFairyStaminaKey", "HudFairyGrowthKey", "HudFrameBackground",
        "HudPlayerFrameBackground", "HudPartyFrameBackground", "HudFairyFrameBackground",
        "HudFairyFrameBackgroundFullGrowth", "HudHealthBar", "HudPartyHealthBar", "HudManaBar", "HudPartyManaBar",
        "HudExperienceLine", "HudFairyStaminaBar", "HudFairyGrowthBar", "HudFairyGrowthBarFullGrowth",
        "HudPortraitHalo", "HudPortraitHaloLeader", "HudPortraitHaloDead", "HudPortraitDisc", "HudPortraitDiscLeader",
        "HudPortraitDiscDead", "HudPartyPortraitHalo", "HudPartyPortraitHaloLeader", "HudPartyPortraitHaloDead",
        "HudPartyPortraitDisc", "HudPartyPortraitDiscLeader", "HudPartyPortraitDiscDead", "HudLevelHexagon",
        "HudFairyOrb", "HudFairyOrbBackground", "HudFairyOrbRing", "HudFairyOrbGlow", "HudFairyOrbGlowFullGrowth",
        "HudInviteCard", "HudInviteCardShadow", "HudInviteStrip", "HudInvitePartyLabel", "HudInviteSeconds",
        "HudInviteName", "HudInviteText", "HudInviteAccept", "HudInviteDecline", "HudInviteMeterBackground",
        "HudInviteMeterFill",
        "ItemCell", "ItemCooldown", "ItemCount", "ItemDropRing", "ItemTooltip", "ItemTooltipChip",
        "ItemTooltipChipLabel", "ItemTooltipDescription", "ItemTooltipEquipped", "ItemTooltipEquippedLabel",
        "ItemTooltipFit", "ItemTooltipFitLabel", "ItemTooltipFits", "ItemTooltipFooter", "ItemTooltipGemLevel",
        "ItemTooltipGemLevelCurrent", "ItemTooltipKey", "ItemTooltipLocked", "ItemTooltipName",
        "ItemTooltipRestriction", "ItemTooltipRestrictionLabel", "ItemTooltipStrong", "ItemTooltipText",
        "ItemTooltipType", "CharacterPreview", "CountLabel", "CurrencyAmount", "CurrencyRow", "SectionLabel",
        "TitleTab", "WindowControlIcon", "WindowDivider", "WindowNotice", "WindowNoticeText"
    ];

    private static readonly string[] ButtonBoxNames = ["normal", "hover", "pressed", "disabled", "focus"];

    private static readonly string[] UnusedBuiltInTypes = ["PopupPanel", "ItemList", "FoldableContainer"];

    private static readonly string[] MarginNames = ["margin_left", "margin_top", "margin_right", "margin_bottom"];

    [TestCase]
    public async Task Navy_builds_with_no_missing_keys()
    {
        using var log = new CaptureLog();

        var themes = await ThemeLibrary.BuiltIn.LoadAll();

        AssertThat(log.Warnings.Concat(log.Errors)).IsEmpty();
        AssertThat(themes.Select(theme => theme.Id)).Contains(ThemeLibrary.NavyId);
    }

    [TestCase]
    public async Task Each_type_variation_that_a_client_scene_uses_exists_in_the_built_theme()
    {
        var theme = await BuildNavy();
        var types = theme.GetTypeList().Select(type => type.ToString()).ToHashSet();

        var absent = ClientFolders
            .SelectMany(folder => ScenePaths($"res://{folder}"))
            .SelectMany(path => VariationsOf(path).Select(variation => $"{path}: {variation}"))
            .Where(entry => !types.Contains(entry[(entry.LastIndexOf(' ') + 1)..]))
            .ToList();

        AssertThat(absent).IsEmpty();
    }

    [TestCase]
    public async Task Each_scene_button_inherits_from_its_role_and_each_role_inherits_from_button()
    {
        var theme = await BuildNavy();

        AssertThat(theme.GetTypeVariationBase(ButtonStyle.ScenePrimary)).IsEqual(ButtonStyle.Primary);
        AssertThat(theme.GetTypeVariationBase(ButtonStyle.SceneDestructive)).IsEqual(ButtonStyle.Destructive);

        foreach (var role in new[] { ButtonStyle.Primary, ButtonStyle.Secondary, ButtonStyle.Destructive, ButtonStyle.Ghost })
        {
            AssertThat(theme.GetTypeVariationBase(role)).IsEqual((StringName)"Button");
        }
    }

    [TestCase]
    public async Task Each_role_is_a_complete_button()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var fills = new Dictionary<StringName, Color>
        {
            [ButtonStyle.Primary] = loaded!.Theme.Get(ThemeRegistry.AccentNormal),
            [ButtonStyle.Secondary] = Colors.Transparent,
            [ButtonStyle.Destructive] = loaded.Theme.Get(ThemeRegistry.DestructiveNormal)
        };

        foreach (var (role, fill) in fills)
        {
            AssertThat(theme.GetFontSize("font_size", role)).IsEqual(16);
            AssertThat(((StyleBoxFlat)theme.GetStylebox("normal", role)).BgColor).IsEqual(fill);

            foreach (var state in new[] { "hover", "pressed", "disabled", "focus" })
            {
                AssertThat(theme.HasStylebox(state, role)).IsTrue();
            }
        }
    }

    [TestCase]
    public async Task A_scene_button_takes_its_size_from_the_surface_and_its_colours_from_the_role()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var button = AutoFree(new Button
        {
            Theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders),
            ThemeTypeVariation = ButtonStyle.ScenePrimary
        })!;

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(button);

        AssertThat(button.GetThemeFontSize("font_size")).IsEqual(22);
        AssertThat(button.GetThemeColor("font_color")).IsEqual(loaded!.Theme.Get(ThemeRegistry.TextOnAccent));
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).BgColor).IsEqual(loaded.Theme.Get(ThemeRegistry.AccentNormal));
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("normal")).ShadowSize).IsGreater(0);
        AssertThat(((StyleBoxFlat)button.GetThemeStylebox("disabled")).ShadowSize).IsEqual(0);
    }

    [TestCase]
    public async Task Each_window_variation_derives_from_its_base_and_the_modal_frame_derives_from_the_frame()
    {
        var theme = await BuildNavy();
        var bases = new Dictionary<StringName, StringName>
        {
            [WindowStyle.Frame] = "PanelContainer",
            [WindowStyle.ModalFrame] = WindowStyle.Frame,
            [WindowStyle.TitleBar] = "PanelContainer",
            [WindowStyle.Footer] = "PanelContainer",
            [WindowStyle.Title] = "Label",
            [WindowStyle.Text] = "Label",
            [WindowStyle.Code] = "Label",
            [PopupStyle.Modal] = "PopupPanel",
            [PopupStyle.Scrim] = "Panel"
        };

        foreach (var variation in bases)
        {
            AssertThat(theme.GetTypeVariationBase(variation.Key)).IsEqual(variation.Value);
        }
    }

    [TestCase]
    public async Task A_modal_frame_takes_its_surface_from_the_frame_and_its_shadow_from_the_modal_keys()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
        var frame = (StyleBoxFlat)theme.GetStylebox("panel", WindowStyle.Frame);
        var modal = (StyleBoxFlat)theme.GetStylebox("panel", WindowStyle.ModalFrame);

        AssertThat(frame.BgColor).IsEqual(loaded!.Theme.Get(ThemeRegistry.WindowBackground));
        AssertThat(modal.BgColor).IsEqual(frame.BgColor);
        AssertThat(frame.ShadowSize).IsEqual(loaded.Theme.Get(ThemeRegistry.WindowShadow).Size);
        AssertThat(modal.ShadowSize).IsEqual(loaded.Theme.Get(ThemeRegistry.ModalShadow).Size);
        AssertThat(modal.ShadowColor).IsEqual(loaded.Theme.Get(ThemeRegistry.ModalShadowColor));
    }

    [TestCase]
    public async Task Each_generic_control_variation_derives_from_its_base()
    {
        var theme = await BuildNavy();
        var bases = new Dictionary<StringName, StringName>
        {
            [IconStyle.Icon] = "Label",
            [IconCaptionButtonStyle.Button] = "Button",
            [IconCaptionButtonStyle.ToggledButton] = IconCaptionButtonStyle.Button,
            [IconCaptionButtonStyle.Icon] = IconStyle.Icon,
            [IconButtonStyle.Button] = "Button",
            [SceneMenuItemStyle.Item] = "Button",
            [SceneMenuItemStyle.DestructiveItem] = SceneMenuItemStyle.Item,
            [ListActionRowStyle.Row] = "Button",
            [SceneActionStyle.Action] = "Button",
            [SceneActionStyle.DestructiveAction] = SceneActionStyle.Action,
            [RowIconButtonStyle.Button] = "Button",
            [RowIconButtonStyle.DestructiveButton] = RowIconButtonStyle.Button,
            [SceneFieldStyle.Field] = "LineEdit",
            [SceneFieldStyle.CodeField] = SceneFieldStyle.Field,
            [SceneFieldStyle.Label] = "Label",
            [SceneSearchFieldStyle.Field] = "LineEdit",
            [SceneSearchFieldStyle.Icon] = IconStyle.Icon,
            [SceneSearchFieldStyle.ClearButton] = "Button",
            [CodeFieldStyle.CodeField] = "LineEdit",
            [DropdownStyle.Menu] = "PanelContainer",
            [DropdownStyle.Item] = "Button",
            [ListRowStyle.Row] = "Button",
            [ListRowStyle.Title] = "Label",
            [ListRowStyle.Detail] = "Label",
            [ListRowStyle.MonoDetail] = ListRowStyle.Detail,
            [ListRowStyle.SelectedMark] = "Panel",
            [InlineConfirmationStyle.Panel] = "PanelContainer",
            [InlineConfirmationStyle.Question] = "Label",
            [FadingListStyle.ScrollBar] = "VScrollBar",
            [FadingListStyle.EmptyHint] = "Label",
            [SceneTextStyle.Text] = "Label",
            [SceneTextStyle.TitleText] = SceneTextStyle.Text,
            [SceneTextStyle.SecondaryText] = SceneTextStyle.Text,
            [SceneTextStyle.MonoSecondaryText] = SceneTextStyle.SecondaryText,
            [SceneTextStyle.ErrorText] = SceneTextStyle.Text,
            [LogoStyle.Title] = "Label",
            [LogoStyle.SmallTitle] = LogoStyle.Title,
            [LogoStyle.Caption] = "Label",
            [LogoStyle.SmallCaption] = LogoStyle.Caption,
            [ContinueButtonStyle.Icon] = IconStyle.Icon,
            [ContinueButtonStyle.Caption] = "Label",
            [ContinueButtonStyle.Detail] = "Label",
            [ServerFormStyle.Panel] = "PanelContainer",
            [ServerFormStyle.Title] = "Label",
            [ServerFormStyle.FieldLabel] = SceneFieldStyle.Label,
            [ServerFormStyle.Field] = SceneFieldStyle.Field,
            [ServerFormStyle.MonoField] = ServerFormStyle.Field,
            [ServerLineStyle.Text] = "Label",
            [ServerLineStyle.NameText] = ServerLineStyle.Text,
            [ServerLineStyle.DetailText] = ServerLineStyle.Text,
            [ServerLineStyle.Mark] = "Panel",
            [CharacterSelectStyle.Scrim] = "Panel",
            [CharacterSelectStyle.HeaderAccountName] = "Label",
            [CharacterSelectStyle.HeaderDivider] = "Panel",
            [CharacterSelectStyle.HeaderSceneAction] = SceneActionStyle.Action,
            [CharacterSelectStyle.HeaderActionIcon] = IconStyle.Icon,
            [StandNameplateStyle.Plate] = "PanelContainer",
            [StandNameplateStyle.SelectedPlate] = StandNameplateStyle.Plate,
            [StandNameplateStyle.FadedPlate] = StandNameplateStyle.Plate,
            [StandNameplateStyle.Name] = "Label",
            [StandNameplateStyle.Detail] = "Label",
            [StandNameplateStyle.Mark] = "Panel",
            [InventoryWindowStyle.Tab] = "Button",
            [InventoryWindowStyle.CharacterPreview] = "Panel",
            [InventoryWindowStyle.CurrencyRow] = "PanelContainer",
            [InventoryWindowStyle.CurrencyAmount] = "Label",
            [InventoryWindowStyle.Divider] = "Panel",
            [InventoryWindowStyle.SectionLabel] = "Label",
            [InventoryWindowStyle.SlotCount] = "Label",
            [InventoryWindowStyle.SortIcon] = IconStyle.Icon,
            [BagUnlockFormStyle.Form] = "PanelContainer",
            [BagUnlockFormStyle.Text] = "Label",
            [ItemCellStyle.Cell] = "Panel",
            [ItemCellStyle.Cooldown] = "Panel",
            [ItemCellStyle.Count] = "Label",
            [ItemCellStyle.DropRing] = "Panel",
            [ItemTooltipStyle.Tooltip] = "PanelContainer",
            [ItemTooltipStyle.Lines] = "VBoxContainer",
            [ItemTooltipStyle.Row] = "HBoxContainer",
            [ItemTooltipStyle.LevelChip] = "PanelContainer",
            [ItemTooltipStyle.EquippedChip] = "PanelContainer",
            [ItemTooltipStyle.ItemTypeChip] = "PanelContainer",
            [ItemTooltipStyle.RestrictionChip] = "PanelContainer",
            [ItemTooltipStyle.Footer] = "PanelContainer",
            [ItemTooltipStyle.GemLevel] = "PanelContainer",
            [ItemTooltipStyle.CurrentGemLevel] = ItemTooltipStyle.GemLevel,
            [ItemTooltipStyle.Name] = "Label",
            [ItemTooltipStyle.GreyName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.GreenName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.PurpleName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.RedOrangeName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.GoldName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.QuestName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.GemName] = ItemTooltipStyle.Name,
            [ItemTooltipStyle.TypeLine] = "Label",
            [ItemTooltipStyle.LevelChipText] = "Label",
            [ItemTooltipStyle.EquippedChipText] = "Label",
            [ItemTooltipStyle.ItemTypeChipText] = "Label",
            [ItemTooltipStyle.RestrictionChipText] = "Label",
            [ItemTooltipStyle.Text] = "Label",
            [ItemTooltipStyle.DescriptionText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.LabelText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.ItemTypesHeadingText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.GemLevelText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.CurrentGemLevelText] = ItemTooltipStyle.GemLevelText,
            [ItemTooltipStyle.WornStatText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.RequirementText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.UnmetRequirementText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.BonusText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.StaminaText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.GrowthText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.FullGrowthText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.EmptySocketText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.SocketGemText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.SocketBonusText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.LockedText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.ExpiryText] = ItemTooltipStyle.Text,
            [ItemTooltipStyle.LastDayExpiryText] = ItemTooltipStyle.ExpiryText,
            [ItemTooltipStyle.ExpiredExpiryText] = ItemTooltipStyle.ExpiryText
        };

        foreach (var variation in bases)
        {
            AssertThat(theme.GetTypeVariationBase(variation.Key))
                .OverrideFailureMessage($"{variation.Key} does not derive from {variation.Value}")
                .IsEqual(variation.Value);
        }
    }

    [TestCase]
    public async Task Each_base_button_variation_is_a_complete_button()
    {
        var theme = await BuildNavy();
        var buttons = new[]
        {
            IconCaptionButtonStyle.Button, IconButtonStyle.Button, SceneMenuItemStyle.Item, ListActionRowStyle.Row,
            SceneActionStyle.Action, RowIconButtonStyle.Button, SceneSearchFieldStyle.ClearButton, DropdownStyle.Item,
            ButtonStyle.Ghost, InventoryWindowStyle.Tab
        };

        foreach (var button in buttons)
        {
            AssertThat(theme.GetFontList(button)).OverrideFailureMessage($"{button} has no font").Contains("font");
            AssertThat(theme.GetFontSizeList(button))
                .OverrideFailureMessage($"{button} has no font size")
                .Contains("font_size");
        }

        foreach (var button in buttons.Append(ListRowStyle.Row))
        {
            foreach (var name in ButtonBoxNames)
            {
                AssertThat(theme.HasStylebox(name, button))
                    .OverrideFailureMessage($"{button} has no {name} StyleBox")
                    .IsTrue();
            }
        }
    }

    [TestCase]
    public async Task Each_base_field_variation_is_a_complete_field()
    {
        var theme = await BuildNavy();

        foreach (var field in new[] { SceneFieldStyle.Field, SceneSearchFieldStyle.Field })
        {
            AssertThat(theme.GetFontList(field)).OverrideFailureMessage($"{field} has no font").Contains("font");

            foreach (var name in new[] { "normal", "read_only", "focus" })
            {
                AssertThat(theme.HasStylebox(name, field))
                    .OverrideFailureMessage($"{field} has no {name} StyleBox")
                    .IsTrue();
            }
        }
    }

    [TestCase]
    public async Task Each_base_label_variation_is_a_complete_label()
    {
        var theme = await BuildNavy();
        var labels = new[]
        {
            SceneTextStyle.Text, LogoStyle.Title, LogoStyle.Caption, ContinueButtonStyle.Caption,
            ContinueButtonStyle.Detail, ServerFormStyle.Title, ServerLineStyle.Text,
            CharacterSelectStyle.HeaderAccountName, StandNameplateStyle.Name, StandNameplateStyle.Detail,
            InventoryWindowStyle.CurrencyAmount, InventoryWindowStyle.SectionLabel, InventoryWindowStyle.SlotCount,
            BagUnlockFormStyle.Text, ItemCellStyle.Count, ItemTooltipStyle.Name, ItemTooltipStyle.TypeLine,
            ItemTooltipStyle.LevelChipText, ItemTooltipStyle.EquippedChipText, ItemTooltipStyle.ItemTypeChipText,
            ItemTooltipStyle.RestrictionChipText,
            ItemTooltipStyle.Text
        };

        foreach (var label in labels)
        {
            AssertThat(theme.HasColor("font_color", label)).OverrideFailureMessage($"{label} has no colour").IsTrue();
            AssertThat(theme.HasFont("font", label)).OverrideFailureMessage($"{label} has no font").IsTrue();
            AssertThat(theme.HasFontSize("font_size", label))
                .OverrideFailureMessage($"{label} has no font size")
                .IsTrue();
        }
    }

    [TestCase]
    public async Task A_scene_text_takes_its_shadow_from_the_scene_text_keys()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);
        var label = AutoFree(new Label
        {
            Theme = ThemeLibrary.Compose(loaded!, StyleCatalog.Builders),
            ThemeTypeVariation = SceneTextStyle.TitleText
        })!;
        var shadow = loaded!.Theme.Get(ThemeRegistry.SceneTextShadow);

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(label);

        AssertThat(label.GetThemeColor("font_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.SceneTextPrimary));
        AssertThat(label.GetThemeColor("font_shadow_color")).IsEqual(loaded.Theme.Get(ThemeRegistry.SceneTextShadowColor));
        AssertThat(label.GetThemeConstant("shadow_offset_y")).IsEqual((int)shadow.Offset.Y);
        AssertThat(label.GetThemeConstant("shadow_outline_size")).IsEqual(shadow.Size);
    }

    [TestCase]
    public async Task Each_base_control_is_complete()
    {
        var theme = await BuildNavy();
        var boxes = new Dictionary<StringName, string[]>
        {
            ["Button"] = ["normal", "hover", "pressed", "disabled", "focus"],
            ["CheckBox"] = ["normal", "hover", "pressed", "hover_pressed", "disabled", "focus"],
            ["LineEdit"] = ["normal", "read_only", "focus"],
            ["VScrollBar"] = ["scroll", "grabber", "grabber_highlight", "grabber_pressed"]
        };

        AssertThat(theme.HasColor("font_color", "Label")).IsTrue();

        foreach (var control in boxes)
        {
            foreach (var name in control.Value)
            {
                AssertThat(theme.HasStylebox(name, control.Key))
                    .OverrideFailureMessage($"{control.Key} has no {name} StyleBox")
                    .IsTrue();
            }
        }
    }

    [TestCase]
    public async Task A_built_in_type_that_no_node_uses_is_not_in_the_built_theme()
    {
        var theme = await BuildNavy();
        var types = theme.GetTypeList().Select(type => type.ToString()).ToList();

        AssertThat(types).NotContains(UnusedBuiltInTypes);
    }

    [TestCase]
    public void The_legacy_theme_has_no_entry_for_a_migrated_type()
    {
        var legacy = (Theme)ResourceLoader.Load(LegacyThemePath, "", ResourceLoader.CacheMode.Ignore);
        var types = legacy.GetTypeList().Select(type => type.ToString()).ToList();

        AssertThat(types).NotContains(MigratedTypes);
    }

    [TestCase]
    public async Task Each_layout_variation_derives_from_its_container_and_holds_its_spacing_step()
    {
        var theme = await BuildNavy();
        var gaps = new LayoutVariation[]
        {
            new LayoutVariation(BaseControlStyle.HBoxGap4, "HBoxContainer", Spacing.Space4),
            new LayoutVariation(BaseControlStyle.HBoxGap8, "HBoxContainer", Spacing.Space8),
            new LayoutVariation(BaseControlStyle.HBoxGap12, "HBoxContainer", Spacing.Space12),
            new LayoutVariation(BaseControlStyle.HBoxGap16, "HBoxContainer", Spacing.Space16),
            new LayoutVariation(BaseControlStyle.HBoxGap24, "HBoxContainer", Spacing.Space24),
            new LayoutVariation(BaseControlStyle.VBoxGap4, "VBoxContainer", Spacing.Space4),
            new LayoutVariation(BaseControlStyle.VBoxGap8, "VBoxContainer", Spacing.Space8),
            new LayoutVariation(BaseControlStyle.VBoxGap12, "VBoxContainer", Spacing.Space12),
            new LayoutVariation(BaseControlStyle.VBoxGap16, "VBoxContainer", Spacing.Space16),
            new LayoutVariation(BaseControlStyle.VBoxGap24, "VBoxContainer", Spacing.Space24)
        };
        var insets = new LayoutVariation[]
        {
            new LayoutVariation(BaseControlStyle.Inset8, "MarginContainer", Spacing.Space8),
            new LayoutVariation(BaseControlStyle.Inset12, "MarginContainer", Spacing.Space12),
            new LayoutVariation(BaseControlStyle.Inset16, "MarginContainer", Spacing.Space16),
            new LayoutVariation(BaseControlStyle.Inset20, "MarginContainer", Spacing.Space20),
            new LayoutVariation(BaseControlStyle.Inset24, "MarginContainer", Spacing.Space24)
        };

        foreach (var gap in gaps)
        {
            AssertThat(theme.GetTypeVariationBase(gap.Name)).IsEqual(gap.Container);
            AssertThat(theme.GetConstant("separation", gap.Name)).IsEqual(gap.Step);
        }

        foreach (var inset in insets)
        {
            AssertThat(theme.GetTypeVariationBase(inset.Name)).IsEqual(inset.Container);

            foreach (var side in MarginNames)
            {
                AssertThat(theme.GetConstant(side, inset.Name)).IsEqual(inset.Step);
            }
        }
    }

    [TestCase]
    public async Task A_container_with_a_layout_variation_shows_the_spacing_step()
    {
        var theme = await BuildNavy();
        var row = AutoFree(new HBoxContainer { Theme = theme, ThemeTypeVariation = BaseControlStyle.HBoxGap12 })!;
        var column = AutoFree(new VBoxContainer { Theme = theme, ThemeTypeVariation = BaseControlStyle.VBoxGap24 })!;
        var inset = AutoFree(new MarginContainer { Theme = theme, ThemeTypeVariation = BaseControlStyle.Inset16 })!;
        var root = ((SceneTree)Engine.GetMainLoop()).Root;

        root.AddChild(row);
        root.AddChild(column);
        root.AddChild(inset);

        AssertThat(row.GetThemeConstant("separation")).IsEqual(Spacing.Space12);
        AssertThat(column.GetThemeConstant("separation")).IsEqual(Spacing.Space24);

        foreach (var side in MarginNames)
        {
            AssertThat(inset.GetThemeConstant(side)).IsEqual(Spacing.Space16);
        }
    }

    [TestCase]
    public void Each_separation_or_margin_override_in_a_migrated_scene_is_a_spacing_step()
    {
        AssertThat(MigratedScenes.Where(path => !FileAccess.FileExists(path))).IsEmpty();

        var invalid = MigratedScenes
            .SelectMany(path => SpacingOverridesOf(path)
                .Where(constant => constant.Value != 0 && !Spacing.Steps.Contains(constant.Value))
                .Select(constant => $"{path}: {constant.Name} = {constant.Value}"))
            .ToList();

        AssertThat(invalid)
            .OverrideFailureMessage($"These overrides are not spacing steps: {string.Join(", ", invalid)}")
            .IsEmpty();
    }

    [TestCase]
    public async Task The_committed_theme_resources_match_the_generator_output()
    {
        var stale = await ThemeLibrary.FindStale(StyleCatalog.Builders);

        AssertThat(stale)
            .OverrideFailureMessage($"{string.Join(", ", stale)} is not the generator output. Run Project > Tools > Regenerate first-party themes in the editor.")
            .IsEmpty();
    }

    private static async Task<Theme> BuildNavy()
    {
        var loaded = await ThemeLibrary.BuiltIn.Load(ThemeLibrary.NavyId);

        return ThemeLibrary.Compose(loaded!, StyleCatalog.Builders);
    }

    private static IEnumerable<string> ScenePaths(string folder)
    {
        foreach (var file in DirAccess.GetFilesAt(folder).Where(file => file.EndsWith(".tscn")))
        {
            yield return $"{folder}/{file}";
        }

        foreach (var directory in DirAccess.GetDirectoriesAt(folder))
        {
            foreach (var path in ScenePaths($"{folder}/{directory}"))
            {
                yield return path;
            }
        }
    }

    private static IEnumerable<string> VariationsOf(string scenePath)
    {
        return ThemeTypeVariation()
            .Matches(FileAccess.GetFileAsString(scenePath))
            .Select(match => match.Groups[1].Value)
            .Distinct();
    }

    private static IEnumerable<ConstantOverride> SpacingOverridesOf(string scenePath)
    {
        return SpacingOverride()
            .Matches(FileAccess.GetFileAsString(scenePath))
            .Select(match => new ConstantOverride(match.Groups[1].Value, int.Parse(match.Groups[2].Value)));
    }

    [GeneratedRegex("^theme_type_variation = &\"([^\"]+)\"", RegexOptions.Multiline)]
    private static partial Regex ThemeTypeVariation();

    [GeneratedRegex("^theme_override_constants/((?:h_|v_)?separation|margin_(?:left|top|right|bottom)) = (-?\\d+)", RegexOptions.Multiline)]
    private static partial Regex SpacingOverride();

    private record LayoutVariation(StringName Name, StringName Container, int Step);

    private record ConstantOverride(string Name, int Value);
}
