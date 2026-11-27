using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Messages.Chat;
using Top.Client.UI;
using Top.Client.UI.Buttons;
using Top.Client.UI.Theming;

namespace Top.Client.Features.Chat;

public static class ChatPanelStyle
{
    public static readonly StringName Panel = "ChatPanel";

    public static readonly StringName TabRow = "ChatTabRow";

    public static readonly StringName Tab = "ChatTab";

    public static readonly StringName PrivateMessageTab = "ChatPrivateMessageTab";

    public static readonly StringName TabCloseButton = "ChatTabCloseButton";

    public static readonly StringName TabListButton = "ChatTabListButton";

    public static readonly StringName TabListItem = "ChatTabListItem";

    public static readonly StringName Body = "ChatBody";

    public static readonly StringName InputRow = "ChatInputRow";

    public static readonly StringName Message = "ChatMessage";

    public static readonly StringName Input = "ChatInput";

    public static readonly StringName SendChannelButton = "ChatSendChannelButton";

    public static readonly StringName SendChannelItem = "ChatSendChannelItem";

    public static readonly StringName SendChannelKey = "ChatSendChannelKey";

    public static readonly StringName IconButton = "ChatIconButton";

    public static readonly StringName Picker = "ChatPicker";

    public static readonly StringName PickerCells = "ChatPickerCells";

    public static readonly StringName PickerCell = "ChatPickerCell";

    public static readonly StringName UnreadMarkName = "unread_mark";

    public const int TabCloseSize = 18;

    public const int TabCloseEndMargin = Spacing.Space4;

    private const int TabRowHorizontalMargin = Spacing.Space4;

    private const int TabFontSize = 13;

    private const int TabHorizontalMargin = 10;

    private const int TabVerticalMargin = Spacing.Space8;

    private const int TabIndicatorWidth = 2;

    private const int UnreadMarkGap = 6;

    private const int TabCloseFontSize = 14;

    private const int TabListButtonHorizontalMargin = Spacing.Space8;

    private const int UnreadMarkSize = 7;

    private const float UnreadMarkEdgeStart = 0.72f;

    private const int MessageFontSize = 14;

    private const int LineSeparation = 3;

    private const int HighlightRadius = 2;

    private const int HighlightHorizontalExpand = Spacing.Space4;

    private const int ShadowOffsetX = 0;

    private const int ShadowOffsetY = 1;

    private const int ShadowOutlineSize = 2;

    private const int InputRowHorizontalMargin = 6;

    private const int InputRowVerticalMargin = Spacing.Space4;

    private const int InputFontSize = 14;

    private const int InputHorizontalMargin = Spacing.Space8;

    private const int SendChannelFontSize = 13;

    private const int SendChannelHorizontalMargin = Spacing.Space8;

    private const int SendChannelKeyFontSize = 12;

    private const int SendChannelKeyMargin = Spacing.Space8;

    private const int IconFontSize = 20;

    private const int PickerPadding = 6;

    private const int PickerCellSpacing = 2;

    private const int PickerCellMargin = 5;

    private const int PickerCellPressedShift = 1;

    private static readonly StringName PanelContainerType = "PanelContainer";

    private static readonly StringName RichTextLabelType = "RichTextLabel";

    private static readonly StringName LineEditType = "LineEdit";

    private static readonly StringName ButtonType = "Button";

    private static readonly StringName LabelType = "Label";

    private static readonly StringName GridContainerType = "GridContainer";

    private static readonly string[] IconColorNames =
    [
        "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_hover_pressed_color",
        "icon_focus_color", "icon_disabled_color"
    ];

    private static readonly IReadOnlyDictionary<ChatChannel, ColorKey> ChannelColors =
        new Dictionary<ChatChannel, ColorKey>
        {
            [ChatChannel.Local] = ThemeRegistry.ChatLocal,
            [ChatChannel.Party] = ThemeRegistry.ChatParty,
            [ChatChannel.Guild] = ThemeRegistry.ChatGuild,
            [ChatChannel.World] = ThemeRegistry.ChatWorld,
            [ChatChannel.Trade] = ThemeRegistry.ChatTrade,
            [ChatChannel.PrivateMessage] = ThemeRegistry.ChatPrivateMessage,
            [ChatChannel.System] = ThemeRegistry.ChatSystem
        };

    private static readonly IReadOnlyDictionary<ChatChannel, ColorKey> PrefixBackgrounds =
        new Dictionary<ChatChannel, ColorKey>
        {
            [ChatChannel.Party] = ThemeRegistry.ChatPrefixBackgroundParty,
            [ChatChannel.Guild] = ThemeRegistry.ChatPrefixBackgroundGuild,
            [ChatChannel.World] = ThemeRegistry.ChatPrefixBackgroundWorld,
            [ChatChannel.Trade] = ThemeRegistry.ChatPrefixBackgroundTrade,
            [ChatChannel.PrivateMessage] = ThemeRegistry.ChatPrefixBackgroundPrivateMessage
        };

    private static readonly ChatChannel[] SendChannels =
        [ChatChannel.Local, ChatChannel.Party, ChatChannel.Guild, ChatChannel.World, ChatChannel.Trade];

    private static readonly ChatChannel[] TargetChannels = [.. SendChannels, ChatChannel.PrivateMessage];

    private static readonly ChatChannel[] HighlightChannels = SendChannels;

    private static readonly ChatChannel[] FixedChannels =
        [ChatChannel.Party, ChatChannel.Guild, ChatChannel.PrivateMessage];

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> MessageVariations =
        NameEach(ChannelColors.Keys, Message, string.Empty);

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> HighlightedMessageVariations =
        NameEach(HighlightChannels, Message, "Highlighted");

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> InputVariations =
        NameEach(TargetChannels, Input, string.Empty);

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> SendChannelButtonVariations =
        NameEach(TargetChannels, SendChannelButton, string.Empty);

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> FixedSendChannelButtonVariations =
        NameEach(FixedChannels, SendChannelButton, "Fixed");

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> PrefixSendChannelButtonVariations =
        NameEach(PrefixBackgrounds.Keys, SendChannelButton, "Prefix");

    private static readonly IReadOnlyDictionary<ChatChannel, StringName> SendChannelItemVariations =
        NameEach(SendChannels, SendChannelItem, string.Empty);

    public static StringName FindMessageVariation(ChatChannel channel, bool isHighlighted)
    {
        return isHighlighted ? HighlightedMessageVariations[channel] : MessageVariations[channel];
    }

    public static StringName FindInputVariation(ChatChannel channel)
    {
        return InputVariations[channel];
    }

    public static StringName FindSendChannelButtonVariation(ChatChannel channel, bool isFixed, bool hasPrefix)
    {
        return hasPrefix ? PrefixSendChannelButtonVariations[channel]
            : isFixed ? FixedSendChannelButtonVariations[channel]
            : SendChannelButtonVariations[channel];
    }

    public static StringName FindSendChannelItemVariation(ChatChannel channel)
    {
        return SendChannelItemVariations[channel];
    }

    public static void Build(Theme theme, ThemeContext context)
    {
        var border = context.Get(ThemeRegistry.ChatBorder);
        var borderWidth = context.Get(ThemeRegistry.BorderWidth);
        var controlRadius = context.Get(ThemeRegistry.ControlRadius);

        var background = context.Get(ThemeRegistry.ChatBackground);
        var windowRadius = context.Get(ThemeRegistry.WindowRadius);
        var innerRadius = Math.Max(0, windowRadius - borderWidth);
        var frame = StyleBoxFactory.CreateBordered(Colors.Transparent, border, borderWidth, windowRadius, borderWidth,
            borderWidth);
        var body = StyleBoxFactory.CreateFlat(background, StyleBoxFactory.SquareCorner);
        var inputRow = StyleBoxFactory.CreateFlat(background, StyleBoxFactory.SquareCorner, InputRowHorizontalMargin);

        frame.DrawCenter = false;
        body.CornerRadiusTopLeft = innerRadius;
        body.CornerRadiusTopRight = innerRadius;
        inputRow.BorderColor = border;
        inputRow.BorderWidthTop = borderWidth;
        inputRow.ContentMarginTop = borderWidth + InputRowVerticalMargin;
        inputRow.ContentMarginBottom = InputRowVerticalMargin;
        inputRow.CornerRadiusBottomLeft = innerRadius;
        inputRow.CornerRadiusBottomRight = innerRadius;

        theme.SetTypeVariation(Panel, PanelContainerType);
        theme.SetStylebox("panel", Panel, frame);
        theme.SetTypeVariation(Body, PanelContainerType);
        theme.SetStylebox("panel", Body, body);
        theme.SetTypeVariation(InputRow, PanelContainerType);
        theme.SetStylebox("panel", InputRow, inputRow);

        AddTabRow(theme, context, border, borderWidth);
        AddMessages(theme, context);
        AddInputs(theme, context, border, borderWidth, controlRadius);
        AddSendChannelButtons(theme, context, border, borderWidth, controlRadius);
        AddSendChannelItems(theme, context);
        AddIconButton(theme, context);
        AddPicker(theme, context, borderWidth, controlRadius, windowRadius);
    }

    private static Dictionary<ChatChannel, StringName> NameEach(IEnumerable<ChatChannel> channels, StringName baseName,
        string state)
    {
        return channels.ToDictionary(channel => channel, channel =>
            new StringName(state + (channel == ChatChannel.Local ? string.Empty : channel.ToString()) + baseName));
    }

    private static void AddTabRow(Theme theme, ThemeContext context, Color border, int borderWidth)
    {
        var row = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner, TabRowHorizontalMargin);
        var rest = StyleBoxFactory.CreateEmpty(TabHorizontalMargin, TabVerticalMargin);
        var selected = StyleBoxFactory.CreateFlat(Colors.Transparent, StyleBoxFactory.SquareCorner, TabHorizontalMargin,
            TabVerticalMargin);
        var unread = context.Get(ThemeRegistry.ChatTabUnread);

        row.DrawCenter = false;
        row.BorderColor = border;
        row.BorderWidthBottom = borderWidth;
        row.ContentMarginBottom = borderWidth;
        selected.DrawCenter = false;
        selected.BorderColor = context.Get(ThemeRegistry.ChatTabIndicator);
        selected.BorderWidthBottom = TabIndicatorWidth;

        theme.SetTypeVariation(TabRow, PanelContainerType);
        theme.SetStylebox("panel", TabRow, row);

        theme.SetTypeVariation(Tab, ButtonType);
        ButtonStates.SetRestTextColor(theme, Tab, context.Get(ThemeRegistry.ChatTabText));
        ButtonStates.SetHoverTextColor(theme, Tab, context.Get(ThemeRegistry.ChatTabTextSelected));
        SetTabBoxes(theme, Tab, rest, selected);
        theme.SetFont("font", Tab, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", Tab, TabFontSize);
        SetUnreadMark(theme, Tab, unread);

        var closeMargin = TabCloseEndMargin + TabCloseSize + UnreadMarkGap;
        var privateMessageRest = (StyleBox)rest.Duplicate();
        var privateMessageSelected = (StyleBox)selected.Duplicate();

        privateMessageRest.ContentMarginRight = closeMargin;
        privateMessageSelected.ContentMarginRight = closeMargin;
        theme.SetTypeVariation(PrivateMessageTab, Tab);
        SetTabBoxes(theme, PrivateMessageTab, privateMessageRest, privateMessageSelected);

        AddTabCloseButton(theme, context);
        AddTabList(theme, context, unread);
    }

    private static void SetTabBoxes(Theme theme, StringName type, StyleBox rest, StyleBox selected)
    {
        theme.SetStylebox("normal", type, rest);
        theme.SetStylebox("hover", type, rest);
        theme.SetStylebox("pressed", type, selected);
        theme.SetStylebox("hover_pressed", type, selected);
        theme.SetStylebox("focus", type, StyleBoxFactory.CreateEmpty());
    }

    private static void SetUnreadMark(Theme theme, StringName type, Color unread)
    {
        theme.SetConstant("h_separation", type, UnreadMarkGap);
        theme.SetIcon(UnreadMarkName, type, CreateUnreadMark());

        foreach (var name in IconColorNames)
        {
            theme.SetColor(name, type, unread);
        }
    }

    private static void AddTabCloseButton(Theme theme, ThemeContext context)
    {
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(TabCloseButton, ButtonType);
        ButtonStates.SetTextColors(theme, TabCloseButton,
            rest: context.Get(ThemeRegistry.ChatTabText),
            hover: context.Get(ThemeRegistry.ChatTabTextSelected),
            disabled: context.Get(ThemeRegistry.ChatTabText));
        ButtonStates.SetBoxes(theme, TabCloseButton,
            rest: empty,
            hover: StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatBorder),
                context.Get(ThemeRegistry.ControlRadius)),
            focus: empty);
        theme.SetFont("font", TabCloseButton, IconStyle.Font);
        theme.SetFontSize("font_size", TabCloseButton, TabCloseFontSize);
    }

    private static void AddTabList(Theme theme, ThemeContext context, Color unread)
    {
        var rest = StyleBoxFactory.CreateEmpty(TabListButtonHorizontalMargin);
        var open = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatBorder),
            context.Get(ThemeRegistry.ControlRadius), TabListButtonHorizontalMargin);

        theme.SetTypeVariation(TabListButton, ButtonType);
        ButtonStates.SetRestTextColor(theme, TabListButton, context.Get(ThemeRegistry.ChatTabText));
        ButtonStates.SetHoverTextColor(theme, TabListButton, context.Get(ThemeRegistry.ChatTabTextSelected));
        ButtonStates.SetBoxes(theme, TabListButton, rest: rest, hover: rest, focus: StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("pressed", TabListButton, open);
        theme.SetStylebox("hover_pressed", TabListButton, open);
        theme.SetFont("font", TabListButton, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));
        theme.SetFontSize("font_size", TabListButton, TabFontSize);
        SetUnreadMark(theme, TabListButton, unread);

        theme.SetTypeVariation(TabListItem, DropdownStyle.Item);
        SetUnreadMark(theme, TabListItem, unread);
    }

    private static GradientTexture2D CreateUnreadMark()
    {
        return new GradientTexture2D
        {
            Width = UnreadMarkSize,
            Height = UnreadMarkSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f),
            Gradient = new Gradient
            {
                Offsets = [0f, UnreadMarkEdgeStart, 1f],
                Colors = [Colors.White, Colors.White, new Color(Colors.White, 0f)]
            }
        };
    }

    private static void AddMessages(Theme theme, ThemeContext context)
    {
        theme.SetTypeVariation(Message, RichTextLabelType);
        theme.SetColor("font_shadow_color", Message, context.Get(ThemeRegistry.ChatTextShadow));
        theme.SetConstant("shadow_offset_x", Message, ShadowOffsetX);
        theme.SetConstant("shadow_offset_y", Message, ShadowOffsetY);
        theme.SetConstant("shadow_outline_size", Message, ShadowOutlineSize);
        theme.SetConstant("line_separation", Message, LineSeparation);
        theme.SetFont("normal_font", Message, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFont("bold_font", Message, context.Get(ThemeRegistry.Body, FontWeight.Bold));
        theme.SetFontSize("normal_font_size", Message, MessageFontSize);
        theme.SetFontSize("bold_font_size", Message, MessageFontSize);
        theme.SetStylebox("normal", Message, StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("focus", Message, StyleBoxFactory.CreateEmpty());

        foreach (var (channel, name) in MessageVariations)
        {
            if (name != Message)
            {
                theme.SetTypeVariation(name, Message);
            }

            theme.SetColor("default_color", name, context.Get(ChannelColors[channel]));
        }

        var highlight = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatHighlightBackground), HighlightRadius);

        highlight.ExpandMarginLeft = HighlightHorizontalExpand;
        highlight.ExpandMarginRight = HighlightHorizontalExpand;

        foreach (var (channel, name) in HighlightedMessageVariations)
        {
            theme.SetTypeVariation(name, MessageVariations[channel]);
            theme.SetStylebox("normal", name, highlight);
        }
    }

    private static void AddInputs(Theme theme, ThemeContext context, Color border, int borderWidth, int radius)
    {
        var focus = StyleBoxFactory.CreateBordered(Colors.Transparent, context.Get(ThemeRegistry.ChatInputBorderFocus),
            borderWidth, radius);

        focus.DrawCenter = false;

        theme.SetTypeVariation(Input, LineEditType);
        theme.SetStylebox("normal", Input, StyleBoxFactory.CreateBordered(
            context.Get(ThemeRegistry.ChatInputBackground), border, borderWidth, radius, InputHorizontalMargin));
        theme.SetStylebox("focus", Input, focus);
        theme.SetFont("font", Input, context.Get(ThemeRegistry.Body, FontWeight.Medium));
        theme.SetFontSize("font_size", Input, InputFontSize);

        foreach (var (channel, name) in InputVariations)
        {
            var color = context.Get(ChannelColors[channel]);

            if (name != Input)
            {
                theme.SetTypeVariation(name, Input);
            }

            theme.SetColor("font_color", name, color);
            theme.SetColor("font_selected_color", name, color);
            theme.SetColor("caret_color", name, color);
        }
    }

    private static void AddSendChannelButtons(Theme theme, ThemeContext context, Color border, int borderWidth,
        int radius)
    {
        var box = StyleBoxFactory.CreateBordered(Colors.Transparent, border, borderWidth, radius,
            SendChannelHorizontalMargin);
        var fixedBox = StyleBoxFactory.CreateBordered(Colors.Transparent, Colors.Transparent, borderWidth, radius,
            SendChannelHorizontalMargin);
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(SendChannelButton, ButtonType);
        ButtonStates.SetBoxes(theme, SendChannelButton, rest: box, hover: box, focus: empty);
        theme.SetFont("font", SendChannelButton, context.Get(ThemeRegistry.Body, FontWeight.Bold));
        theme.SetFontSize("font_size", SendChannelButton, SendChannelFontSize);

        foreach (var (channel, name) in SendChannelButtonVariations)
        {
            var color = context.Get(ChannelColors[channel]);

            if (name != SendChannelButton)
            {
                theme.SetTypeVariation(name, SendChannelButton);
            }

            ButtonStates.SetTextColors(theme, name, rest: color, hover: color, disabled: color);
        }

        foreach (var (channel, name) in FixedSendChannelButtonVariations)
        {
            theme.SetTypeVariation(name, SendChannelButtonVariations[channel]);
            ButtonStates.SetBoxes(theme, name, rest: fixedBox, hover: fixedBox, focus: empty);
        }

        foreach (var (channel, name) in PrefixSendChannelButtonVariations)
        {
            var prefixBox = StyleBoxFactory.CreateBordered(context.Get(PrefixBackgrounds[channel]),
                context.Get(ChannelColors[channel]), borderWidth, radius, SendChannelHorizontalMargin);

            theme.SetTypeVariation(name, SendChannelButtonVariations[channel]);
            ButtonStates.SetBoxes(theme, name, rest: prefixBox, hover: prefixBox, focus: empty);
        }
    }

    private static void AddSendChannelItems(Theme theme, ThemeContext context)
    {
        foreach (var (channel, name) in SendChannelItemVariations)
        {
            var color = context.Get(ChannelColors[channel]);

            theme.SetTypeVariation(name, name == SendChannelItem ? DropdownStyle.Item : SendChannelItem);
            ButtonStates.SetTextColors(theme, name, rest: color, hover: color, disabled: color);
        }

        theme.SetFont("font", SendChannelItem, context.Get(ThemeRegistry.Body, FontWeight.SemiBold));

        theme.SetTypeVariation(SendChannelKey, LabelType);
        theme.SetColor("font_color", SendChannelKey, context.Get(ThemeRegistry.TextLabel));
        theme.SetFont("font", SendChannelKey, context.Get(ThemeRegistry.Mono, FontWeight.Medium));
        theme.SetFontSize("font_size", SendChannelKey, SendChannelKeyFontSize);
        theme.SetStylebox("normal", SendChannelKey, StyleBoxFactory.CreateEmpty(SendChannelKeyMargin));
    }

    private static void AddIconButton(Theme theme, ThemeContext context)
    {
        var empty = StyleBoxFactory.CreateEmpty();

        theme.SetTypeVariation(IconButton, IconButtonStyle.Button);
        ButtonStates.SetTextColors(theme, IconButton,
            rest: context.Get(ThemeRegistry.ChatIcon),
            hover: context.Get(ThemeRegistry.ChatIconHover),
            disabled: context.Get(ThemeRegistry.ChatIcon));
        ButtonStates.SetBoxes(theme, IconButton, rest: empty, hover: empty, focus: empty);
        theme.SetFontSize("font_size", IconButton, IconFontSize);
    }

    private static void AddPicker(Theme theme, ThemeContext context, int borderWidth, int controlRadius,
        int windowRadius)
    {
        var frame = StyleBoxFactory.CreateBordered(context.Get(ThemeRegistry.ChatBackground),
            context.Get(ThemeRegistry.DropdownBorder), borderWidth, windowRadius, borderWidth + PickerPadding,
            borderWidth + PickerPadding);
        var rest = StyleBoxFactory.CreateEmpty(PickerCellMargin, PickerCellMargin);
        var hover = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatGridCellBackgroundHover), controlRadius,
            PickerCellMargin, PickerCellMargin);
        var pressed = StyleBoxFactory.CreateFlat(context.Get(ThemeRegistry.ChatGridCellBackgroundPressed),
            controlRadius, PickerCellMargin, PickerCellMargin);

        pressed.ContentMarginTop = PickerCellMargin + PickerCellPressedShift;
        pressed.ContentMarginBottom = PickerCellMargin - PickerCellPressedShift;

        theme.SetTypeVariation(Picker, PanelContainerType);
        theme.SetStylebox("panel", Picker, frame);

        theme.SetTypeVariation(PickerCells, GridContainerType);
        theme.SetConstant("h_separation", PickerCells, PickerCellSpacing);
        theme.SetConstant("v_separation", PickerCells, PickerCellSpacing);

        theme.SetTypeVariation(PickerCell, ButtonType);
        ButtonStates.SetBoxes(theme, PickerCell, rest: rest, hover: hover, focus: StyleBoxFactory.CreateEmpty());
        theme.SetStylebox("pressed", PickerCell, pressed);
        theme.SetStylebox("hover_pressed", PickerCell, pressed);

        foreach (var name in IconColorNames)
        {
            theme.SetColor(name, PickerCell, Colors.White);
        }
    }
}
