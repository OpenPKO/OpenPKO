using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Core;
using Top.Client.Messages.Chat;
using Top.Client.Messages.Play.Data;
using Top.Client.UI;
using Top.Client.UI.Fonts;
using Top.Client.UI.Localization;

namespace Top.Client.Features.Chat;

public partial class ChatPanel : Control
{
    private const string ChannelLevelKey = "chat.send.channel-level";

    private const string AddressWordKey = "chat.message.to";

    private const string CloseIconName = "close";

    private const float TabListGap = 2;

    private const float TabListRightInset = 4;

    private const double ChromeFadeSeconds = 0.2;

    private const double LineShowSeconds = 10;

    private const double LineFadeSeconds = 2;

    private const double IdleDelaySeconds = 0.5;

    private const float SendChannelMenuGap = 4;

    private const int EmoticonColumns = 5;

    private static readonly StringName PanelStyleName = "panel";

    private static readonly StringName FontName = "font";

    private static readonly StringName FontSizeName = "font_size";

    private static readonly StringName SeparationName = "separation";

    private static readonly Vector2I SmallestSize = new(360, 160);

    private static readonly Vector2I LargestSize = new(618, 600);

    private static readonly Vector2I DefaultSize = new(520, 300);

    private static readonly Vector2 TopEdgeAxes = new(0f, -1f);

    private static readonly Vector2 RightEdgeAxes = new(1f, 0f);

    private static readonly Vector2 CornerAxes = new(1f, -1f);

    private static readonly Vector2 EmoticonCellSize = new(28, 28);

    private static readonly Dictionary<ChatChannel, string> ChannelKeys = new()
    {
        [ChatChannel.Local] = "chat.channel.local",
        [ChatChannel.Party] = "chat.channel.party",
        [ChatChannel.Guild] = "chat.channel.guild",
        [ChatChannel.World] = "chat.channel.world",
        [ChatChannel.Trade] = "chat.channel.trade"
    };

    private static readonly Dictionary<ChatChannel, string> TagKeys = new()
    {
        [ChatChannel.Local] = "chat.tag.local",
        [ChatChannel.Party] = "chat.tag.party",
        [ChatChannel.Guild] = "chat.tag.guild",
        [ChatChannel.World] = "chat.tag.world",
        [ChatChannel.Trade] = "chat.tag.trade",
        [ChatChannel.PrivateMessage] = "chat.tag.pm",
        [ChatChannel.System] = "chat.tag.system"
    };

    private static readonly Dictionary<ChatTab, string> TabKeys = new()
    {
        [ChatTab.All] = "chat.tab.all",
        [ChatTab.Party] = "chat.tab.party",
        [ChatTab.Guild] = "chat.tab.guild",
        [ChatTab.System] = "chat.tab.system"
    };

    private static readonly StringName ChatAction = "chat";

    private readonly List<TabButton> _tabButtons = [];

    private IReadOnlyList<ChatChannel> _listedSendChannels = [];

    private IReadOnlyList<PrivateMessageChatTab> _listedTabs = [];

    private Localizer _localizer = null!;

    private ChatLog _chat = null!;

    private SystemFeed _systemFeed = null!;

    private ClientSettings _settings = null!;

    private EmoticonSet _emoticons = null!;

    private ChatTab? _shownTab;

    private int _playerLevel;

    private int _inputHistoryIndex;

    private string _draft = string.Empty;

    private string _acceptedInput = string.Empty;

    private InputEmoticonFont? _inputEmoticonFont;

    private bool _isScrolledToBottom = true;

    private ResizeStart? _resizeStart;

    private bool _isActive;

    private bool _isClickThrough;

    private float _chromeAlpha;

    private double _clock;

    private double _lastActiveAt = double.NegativeInfinity;

    private InputRowLook? _inputRowLook;

    [Signal] public delegate void SendRequestedEventHandler(ChatChannel channel, string text);

    [Signal] public delegate void PrivateMessageSendRequestedEventHandler(string targetName, string text);

    [Signal] public delegate void NameMenuRequestedEventHandler(string playerName, Vector2 position);

    [Export] public PanelContainer Frame { get; set; } = null!;

    [Export] public PanelContainer Body { get; set; } = null!;

    [Export] public PanelContainer TabRow { get; set; } = null!;

    [Export] public HBoxContainer Tabs { get; set; } = null!;

    [Export] public ScrollContainer MessageScroll { get; set; } = null!;

    [Export] public VBoxContainer Messages { get; set; } = null!;

    [Export] public PanelContainer InputRow { get; set; } = null!;

    [Export] public LineEdit InputEdit { get; set; } = null!;

    [Export] public Button SendChannelButton { get; set; } = null!;

    [Export] public Control SendChannelMenu { get; set; } = null!;

    [Export] public VBoxContainer SendChannelItems { get; set; } = null!;

    [Export] public Button TabListButton { get; set; } = null!;

    [Export] public Control TabListMenu { get; set; } = null!;

    [Export] public ScrollContainer TabListScroll { get; set; } = null!;

    [Export] public VBoxContainer TabListItems { get; set; } = null!;

    [Export] public Button EmoticonButton { get; set; } = null!;

    [Export] public ChatPicker EmoticonPicker { get; set; } = null!;

    [Export] public Control TopEdge { get; set; } = null!;

    [Export] public Control RightEdge { get; set; } = null!;

    [Export] public Control Corner { get; set; } = null!;

    public bool IsClickThrough
    {
        get => _isClickThrough;
        set
        {
            _isClickThrough = value;
            ApplyActiveState();
        }
    }

    public void Setup(Localizer localizer, ChatLog chat, SystemFeed systemFeed, ClientSettings settings,
        EmoticonSet emoticons)
    {
        _localizer = localizer;
        _chat = chat;
        _systemFeed = systemFeed;
        _settings = settings;
        _emoticons = emoticons;

        chat.MessageAdded += Refresh;
        chat.TabsChanged += Refresh;

        ChangeSize(settings.ChatPanelSize ?? DefaultSize);
        EmoticonPicker.Fill(emoticons.Emoticons.Select(CreateEmoticonCell).ToArray(), EmoticonColumns);
        ApplyInputFont();
        Refresh();
    }

    public override void _Ready()
    {
        var scrollBar = MessageScroll.GetVScrollBar();

        scrollBar.Changed += () =>
        {
            if (_isScrolledToBottom)
            {
                MessageScroll.ScrollVertical = (int)scrollBar.MaxValue;
            }
        };
        scrollBar.ValueChanged += value => _isScrolledToBottom = value + scrollBar.Page >= scrollBar.MaxValue - 1;

        InputEdit.TextSubmitted += Submit;
        InputEdit.TextChanged += ApplyInputText;
        InputEdit.GuiInput += HandleInputKey;
        InputEdit.GetMenu().IdPressed += HandleInputMenuItem;
        SendChannelButton.Pressed += ToggleSendChannelMenu;
        SendChannelMenu.GuiInput += received => AcceptMenuClick(SendChannelMenu, received);
        TabListButton.Pressed += ToggleTabList;
        TabListMenu.GuiInput += received => AcceptMenuClick(TabListMenu, received);
        TabListMenu.VisibilityChanged += () => TabListButton.SetPressedNoSignal(TabListMenu.Visible);
        Resized += LayoutTabs;
        Body.GuiInput += AcceptWheel;
        EmoticonButton.Pressed += () => TogglePicker(EmoticonPicker, EmoticonButton);
        EmoticonPicker.CellPressed += index => InsertEmoticon(_emoticons.Emoticons[index]);
        TopEdge.GuiInput += received => HandleEdgeInput(TopEdge, received, TopEdgeAxes);
        RightEdge.GuiInput += received => HandleEdgeInput(RightEdge, received, RightEdgeAxes);
        Corner.GuiInput += received => HandleEdgeInput(Corner, received, CornerAxes);

        ApplyActiveState();
        CopyInputRowLook();
    }

    public override void _Process(double delta)
    {
        _clock += delta;

        if (InputEdit.HasFocus() || _resizeStart != null || IsPointerOnPanel())
        {
            _lastActiveAt = _clock;
        }

        var isActive = _clock - _lastActiveAt < IdleDelaySeconds;

        if (isActive != _isActive)
        {
            _isActive = isActive;
            ApplyActiveState();
        }

        var chromeAlpha = Mathf.MoveToward(_chromeAlpha, isActive ? 1f : 0f, (float)(delta / ChromeFadeSeconds));
        var isChromeChanged = chromeAlpha != _chromeAlpha;

        _chromeAlpha = chromeAlpha;

        if (isChromeChanged)
        {
            ApplyChromeAlpha();
        }

        if (isChromeChanged || _chromeAlpha < 1f)
        {
            FadeLines(isChromeChanged);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged && IsNodeReady())
        {
            CopyInputRowLook();
            ApplyUnreadMarkers();
            LayoutTabs();

            if (_emoticons is not null)
            {
                ApplyInputFont();
            }
        }
    }

    public override void _Input(InputEvent inputEvent)
    {
        HideMenuOnOutsideInput(SendChannelMenu, SendChannelButton, inputEvent);
        HideMenuOnOutsideInput(TabListMenu, TabListButton, inputEvent);
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        if (inputEvent.IsActionPressed(ChatAction))
        {
            GetViewport().SetInputAsHandled();

            InputEdit.GrabFocus();
            InputEdit.Edit();
        }
        else if (InputEdit.HasFocus() && IsClick(inputEvent))
        {
            InputEdit.ReleaseFocus();
        }
    }

    public void SetPlayer(CharacterState player)
    {
        _playerLevel = player.Level;
    }

    public void OpenPrivateMessageTab(string playerName)
    {
        _chat.OpenPrivateMessageTab(playerName);
        Refresh();
    }

    private void Refresh()
    {
        if (!_tabButtons.Select(tabButton => tabButton.Tab).SequenceEqual(_chat.Tabs))
        {
            AddTabs();
        }

        if (SendChannelMenu.Visible && !_listedSendChannels.SequenceEqual(_chat.SendChannels))
        {
            SendChannelMenu.Hide();
        }

        if (_chat.SelectedTab != _shownTab)
        {
            ApplySelectedTab();
        }
        else
        {
            AddNewLabels();
        }

        ApplyUnreadMarkers();
        LayoutTabs();
        ApplySendTarget();
    }

    private static bool IsClick(InputEvent inputEvent)
    {
        var mouseButton = inputEvent as InputEventMouseButton;

        return mouseButton != null && mouseButton.Pressed
            && (mouseButton.ButtonIndex == MouseButton.Left || mouseButton.ButtonIndex == MouseButton.Right);
    }

    private static float FindLineAlpha(double age)
    {
        return (float)Math.Clamp((LineShowSeconds + LineFadeSeconds - age) / LineFadeSeconds, 0, 1);
    }

    private static void HandleInputMenuItem(long id)
    {
        if ((LineEdit.MenuItems)id is LineEdit.MenuItems.Copy or LineEdit.MenuItems.Cut)
        {
            RestoreClipboardCodes();
        }
    }

    private static void RestoreClipboardCodes()
    {
        DisplayServer.ClipboardSet(EmoticonCharacter.RestoreCodes(DisplayServer.ClipboardGet()));
    }

    private static bool FitsLimit(string text)
    {
        return EmoticonCharacter.RestoreCodes(text).Length <= ChatLog.LongestTextLength;
    }

    private static Button CreateEmoticonCell(Emoticon emoticon)
    {
        return new Button
        {
            ThemeTypeVariation = ChatPanelStyle.PickerCell,
            FocusMode = FocusModeEnum.None,
            Icon = emoticon.Picture,
            ExpandIcon = true,
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Center,
            CustomMinimumSize = EmoticonCellSize,
            TextureFilter = TextureFilterEnum.Nearest
        };
    }

    private void AddTabs()
    {
        foreach (var tabButton in _tabButtons)
        {
            tabButton.Button.Free();
        }

        _tabButtons.Clear();

        var group = new ButtonGroup();

        foreach (var tab in _chat.Tabs)
        {
            var button = new Button
            {
                ThemeTypeVariation = tab is PrivateMessageChatTab ? ChatPanelStyle.PrivateMessageTab : ChatPanelStyle.Tab,
                ToggleMode = true,
                ButtonGroup = group,
                ButtonPressed = tab == _chat.SelectedTab,
                FocusMode = FocusModeEnum.None,
                IconAlignment = HorizontalAlignment.Right
            };

            if (tab is PrivateMessageChatTab privateMessageTab)
            {
                button.Text = privateMessageTab.PlayerName;
                button.AddChild(CreateTabRowCloseButton(privateMessageTab));
            }
            else
            {
                _localizer.Bind(button, Button.PropertyName.Text, TabKeys[tab]);
            }

            button.Toggled += isPressed =>
            {
                if (isPressed)
                {
                    SelectTab(tab);
                }
            };
            Tabs.AddChild(button);
            _tabButtons.Add(new TabButton(tab, button));
        }

        Tabs.MoveChild(TabListButton, -1);
    }

    private Button CreateTabCloseButton(PrivateMessageChatTab tab)
    {
        var closeButton = new Button
        {
            ThemeTypeVariation = ChatPanelStyle.TabCloseButton,
            Text = CloseIconName,
            FocusMode = FocusModeEnum.None,
            CustomMinimumSize = new Vector2(ChatPanelStyle.TabCloseSize, ChatPanelStyle.TabCloseSize),
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };

        closeButton.Pressed += () => Callable.From(() => CloseTab(tab)).CallDeferred();

        return closeButton;
    }

    private Button CreateTabRowCloseButton(PrivateMessageChatTab tab)
    {
        var closeButton = CreateTabCloseButton(tab);

        closeButton.AnchorLeft = 1;
        closeButton.AnchorRight = 1;
        closeButton.AnchorTop = 0.5f;
        closeButton.AnchorBottom = 0.5f;
        closeButton.OffsetLeft = -(ChatPanelStyle.TabCloseEndMargin + ChatPanelStyle.TabCloseSize);
        closeButton.OffsetRight = -ChatPanelStyle.TabCloseEndMargin;
        closeButton.OffsetTop = -ChatPanelStyle.TabCloseSize / 2f;
        closeButton.OffsetBottom = ChatPanelStyle.TabCloseSize / 2f;

        return closeButton;
    }

    private void CloseTab(PrivateMessageChatTab tab)
    {
        _chat.Close(tab);
    }

    private void SelectTab(ChatTab tab)
    {
        _chat.Select(tab);
        SendChannelMenu.Hide();
        TabListMenu.Hide();
        ApplySelectedTab();
        ApplyUnreadMarkers();
        LayoutTabs();
        ApplySendTarget();
    }

    private void LayoutTabs()
    {
        if (_chat is null)
        {
            return;
        }

        var separation = Tabs.GetThemeConstant(SeparationName);
        var privateMessageButtons = _tabButtons.Where(tabButton => tabButton.Tab is PrivateMessageChatTab).ToList();
        var listed = new List<TabButton>();

        ApplyTabListButton([.. privateMessageButtons.Select(tabButton => tabButton.Tab)]);

        if (FindWidth(_tabButtons, separation) - separation > FindTabRoom())
        {
            var room = FindTabRoom() - TabListButton.GetCombinedMinimumSize().X;
            var usedWidth = FindWidth(_tabButtons.Except(privateMessageButtons), separation);

            foreach (var tabButton in privateMessageButtons)
            {
                var width = tabButton.Button.GetCombinedMinimumSize().X + separation;

                if (listed.Count == 0 && usedWidth + width <= room)
                {
                    usedWidth += width;
                }
                else
                {
                    listed.Add(tabButton);
                }
            }

            if (listed.Find(tabButton => tabButton.Tab == _chat.SelectedTab) is { } selected)
            {
                listed.Remove(selected);
                usedWidth += selected.Button.GetCombinedMinimumSize().X + separation;

                while (usedWidth > room && privateMessageButtons.LastOrDefault(tabButton =>
                           tabButton != selected && !listed.Contains(tabButton)) is { } lastInRow)
                {
                    listed.Add(lastInRow);
                    usedWidth -= lastInRow.Button.GetCombinedMinimumSize().X + separation;
                }
            }
        }

        foreach (var tabButton in privateMessageButtons)
        {
            tabButton.Button.Visible = !listed.Contains(tabButton);
        }

        _listedTabs = [.. _chat.RankedPrivateMessageTabs.Where(tab => listed.Any(tabButton => tabButton.Tab == tab))];
        ApplyTabListButton(_listedTabs);
        TabListButton.Visible = _listedTabs.Count > 0;

        if (_listedTabs.Count == 0)
        {
            TabListMenu.Hide();
        }
        else if (TabListMenu.Visible)
        {
            FillTabList();
        }
    }

    private void ApplyTabListButton(IReadOnlyCollection<ChatTab> tabs)
    {
        TabListButton.Text = $"+{tabs.Count}";
        TabListButton.Icon = tabs.Any(_chat.IsUnread)
            ? TabListButton.GetThemeIcon(ChatPanelStyle.UnreadMarkName)
            : null;
    }

    private static float FindWidth(IEnumerable<TabButton> tabButtons, int separation)
    {
        return tabButtons.Sum(tabButton => tabButton.Button.GetCombinedMinimumSize().X + separation);
    }

    private float FindTabRoom()
    {
        return Size.X - Frame.GetThemeStylebox(PanelStyleName).GetMinimumSize().X
            - Body.GetThemeStylebox(PanelStyleName).GetMinimumSize().X
            - TabRow.GetThemeStylebox(PanelStyleName).GetMinimumSize().X;
    }

    private void ToggleTabList()
    {
        if (TabListMenu.Visible)
        {
            TabListMenu.Hide();

            return;
        }

        SendChannelMenu.Hide();
        EmoticonPicker.Hide();
        FillTabList();
        TabListMenu.Show();
    }

    private void FillTabList()
    {
        foreach (var row in TabListItems.GetChildren())
        {
            row.Free();
        }

        foreach (var tab in _listedTabs)
        {
            AddTabListRow(tab);
        }

        var rowRect = TabRow.GetGlobalRect();
        var menuChrome = TabListMenu.GetThemeStylebox(PanelStyleName).GetMinimumSize();
        var highest = InputRow.GetGlobalRect().Position.Y - rowRect.End.Y - TabListGap - menuChrome.Y;

        TabListScroll.CustomMinimumSize = new Vector2(0,
            Math.Max(0, Math.Min(TabListItems.GetCombinedMinimumSize().Y, highest)));
        TabListMenu.ResetSize();
        TabListMenu.GlobalPosition = new Vector2(rowRect.End.X - TabListRightInset - TabListMenu.Size.X,
            rowRect.End.Y + TabListGap);
    }

    private void AddTabListRow(PrivateMessageChatTab tab)
    {
        var row = new HBoxContainer();
        var item = new Button
        {
            ThemeTypeVariation = ChatPanelStyle.TabListItem,
            Text = tab.PlayerName,
            FocusMode = FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            IconAlignment = HorizontalAlignment.Right,
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };

        row.AddChild(item);
        row.AddChild(CreateTabCloseButton(tab));
        TabListItems.AddChild(row);
        item.Icon = _chat.IsUnread(tab) ? item.GetThemeIcon(ChatPanelStyle.UnreadMarkName) : null;
        item.Pressed += () => SelectTab(tab);
    }

    private void ApplySelectedTab()
    {
        _shownTab = _chat.SelectedTab;

        foreach (var tabButton in _tabButtons)
        {
            tabButton.Button.SetPressedNoSignal(tabButton.Tab == _shownTab);
        }

        foreach (var label in Messages.GetChildren())
        {
            label.Free();
        }

        _isScrolledToBottom = true;

        foreach (var message in _chat.FindMessages(_shownTab))
        {
            AddLabel(message, double.NegativeInfinity);
        }
    }

    private void AddNewLabels()
    {
        var messages = _chat.FindMessages(_chat.SelectedTab);
        var next = 0;

        foreach (var label in Messages.GetChildren().Cast<ChatMessageLabel>())
        {
            if (next < messages.Count && ReferenceEquals(label.Message, messages[next]))
            {
                next++;

                continue;
            }

            label.Free();
        }

        for (; next < messages.Count; next++)
        {
            AddLabel(messages[next], _clock);
        }
    }

    private void AddLabel(ChatMessage message, double shownAt)
    {
        var channelTag = _chat.SelectedTab == ChatTab.All ? _localizer.Text(TagKeys[message.Channel]) : null;
        var addressedName = message is PrivateChatMessage privateMessage && _chat.IsOwn(privateMessage)
            ? privateMessage.TargetName
            : null;
        var header = new ChatMessageHeader(channelTag,
            addressedName != null ? _localizer.Text(AddressWordKey) : null,
            addressedName ?? message.SenderName,
            _chat.FindReplyName(message));
        var label = new ChatMessageLabel(message, header, _chat.IsHighlighted(message), shownAt, _emoticons);

        label.MetaClicked += meta => Reply(meta.AsString());
        label.NameMenuRequested += (playerName, position) =>
            EmitSignal(SignalName.NameMenuRequested, playerName, position);
        Messages.AddChild(label);
    }

    private void Reply(string playerName)
    {
        var text = _chat.WriteReply(EmoticonCharacter.RestoreCodes(InputEdit.Text), playerName);

        InputEdit.GrabFocus();
        InputEdit.Edit();
        SetInputText(FitsLimit(text) ? text : _chat.WriteReply(string.Empty, playerName));
    }

    private void ApplyUnreadMarkers()
    {
        foreach (var tabButton in _tabButtons)
        {
            tabButton.Button.Icon = _chat.IsUnread(tabButton.Tab)
                ? tabButton.Button.GetThemeIcon(ChatPanelStyle.UnreadMarkName)
                : null;
        }
    }

    private void ApplySendTarget()
    {
        var input = _chat.ReadInput(EmoticonCharacter.RestoreCodes(InputEdit.Text));
        var channel = input.Target.Channel;

        if (input.Target.PlayerName is { } playerName)
        {
            _localizer.Unbind(SendChannelButton, Button.PropertyName.Text);
            SendChannelButton.Text = playerName;
        }
        else
        {
            _localizer.Bind(SendChannelButton, Button.PropertyName.Text, ChannelKeys[channel]);
        }

        SendChannelButton.ThemeTypeVariation = ChatPanelStyle.FindSendChannelButtonVariation(channel,
            _chat.SelectedTab.FixedTarget != null, input.HasPrefix);
        InputEdit.ThemeTypeVariation = ChatPanelStyle.FindInputVariation(channel);
    }

    private void ToggleSendChannelMenu()
    {
        if (SendChannelMenu.Visible)
        {
            SendChannelMenu.Hide();

            return;
        }

        if (_chat.SelectedTab.FixedTarget != null)
        {
            return;
        }

        EmoticonPicker.Hide();
        TabListMenu.Hide();

        foreach (var item in SendChannelItems.GetChildren())
        {
            item.Free();
        }

        _listedSendChannels = _chat.SendChannels;

        foreach (var channel in _listedSendChannels)
        {
            SendChannelItems.AddChild(CreateSendChannelItem(channel));
        }

        var buttonRect = SendChannelButton.GetGlobalRect();

        SendChannelMenu.ResetSize();
        SendChannelMenu.GlobalPosition = new Vector2(buttonRect.Position.X,
            buttonRect.Position.Y - SendChannelMenuGap - SendChannelMenu.Size.Y);
        SendChannelMenu.Show();
    }

    private Button CreateSendChannelItem(ChatChannel channel)
    {
        var item = new Button
        {
            ThemeTypeVariation = ChatPanelStyle.FindSendChannelItemVariation(channel),
            FocusMode = FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left
        };

        _localizer.Bind(item, Button.PropertyName.Text, ChannelKeys[channel]);
        item.Pressed += () =>
        {
            _chat.ChooseSendChannel(channel);
            SendChannelMenu.Hide();
            ApplySendTarget();
        };

        if (ChatLog.Prefixes.TryGetValue(channel, out var prefix))
        {
            var keyLabel = new Label
            {
                ThemeTypeVariation = ChatPanelStyle.SendChannelKey,
                Text = prefix.ToString(),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                MouseFilter = MouseFilterEnum.Ignore
            };

            item.AddChild(keyLabel);
            keyLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        }

        return item;
    }

    private void TogglePicker(ChatPicker picker, Control opener)
    {
        var isOpen = picker.Visible;

        SendChannelMenu.Hide();
        TabListMenu.Hide();
        EmoticonPicker.Hide();

        if (!isOpen)
        {
            picker.Show(opener, InputRow);
        }
    }

    private void InsertEmoticon(Emoticon emoticon)
    {
        if (!FitsLimit(InputEdit.Text + emoticon.Code))
        {
            return;
        }

        InputEdit.GrabFocus();
        InputEdit.Edit();

        var hasSelection = InputEdit.HasSelection();

        ReplaceInput(hasSelection ? InputEdit.GetSelectionFromColumn() : InputEdit.CaretColumn,
            hasSelection ? InputEdit.GetSelectionToColumn() : InputEdit.CaretColumn,
            EmoticonCharacter.GetCharacter(emoticon.Index).ToString());
        ApplyInputText(InputEdit.Text);
    }

    private void ApplyInputText(string text)
    {
        if (!FitsLimit(text))
        {
            RestoreAcceptedInput(text);

            return;
        }

        var codes = EmoticonCharacter.FindCodes(text);

        if (codes.Count > 0)
        {
            var caretColumn = EmoticonCharacter.ReplaceCodes(text[..InputEdit.CaretColumn]).Length;

            foreach (var code in codes.Reverse())
            {
                ReplaceInput(code.Start, code.End, EmoticonCharacter.GetCharacter(code.EmoticonIndex).ToString());
            }

            InputEdit.CaretColumn = caretColumn;
        }

        _acceptedInput = InputEdit.Text;
        ApplySendTarget();
    }

    private void RestoreAcceptedInput(string text)
    {
        var accepted = _acceptedInput;
        var shortestLength = Math.Min(text.Length, accepted.Length);
        var start = 0;
        var endLength = 0;

        while (start < shortestLength && text[start] == accepted[start])
        {
            start++;
        }

        while (endLength < shortestLength - start
               && text[^(endLength + 1)] == accepted[^(endLength + 1)])
        {
            endLength++;
        }

        ReplaceInput(start, text.Length - endLength, accepted[start..^endLength]);
    }

    private void ReplaceInput(int from, int to, string text)
    {
        InputEdit.Deselect();
        InputEdit.DeleteText(from, to);
        InputEdit.CaretColumn = from;
        InputEdit.InsertTextAtCaret(text);
    }

    private void ApplyInputFont()
    {
        InputEdit.RemoveThemeFontOverride(FontName);

        var themeFont = InputEdit.GetThemeFont(FontName);
        var fontSize = InputEdit.GetThemeFontSize(FontSizeName);
        var textServer = TextServerManager.GetPrimaryInterface();
        var primaryFont = themeFont.GetRids()[0];
        var layout = new PictureFontLayout(fontSize, ChatTextLabel.PictureSize,
            (int)Math.Floor(textServer.FontGetAscent(primaryFont, fontSize)),
            (int)Math.Floor(textServer.FontGetDescent(primaryFont, fontSize)));

        if (_inputEmoticonFont?.Layout != layout)
        {
            _inputEmoticonFont = new InputEmoticonFont(layout, EmoticonFont.Create(_emoticons, layout));
        }

        var font = (Font)themeFont.Duplicate();

        font.Fallbacks = new Godot.Collections.Array<Font>(themeFont.Fallbacks.Prepend(_inputEmoticonFont.File));
        InputEdit.AddThemeFontOverride(FontName, font);
    }

    private void CopyWithCodes(LineEdit.MenuItems item)
    {
        InputEdit.MenuOption((int)item);
        RestoreClipboardCodes();
    }

    private void AcceptWheel(InputEvent received)
    {
        if (received is InputEventMouseButton
            {
                ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft
                or MouseButton.WheelRight
            })
        {
            Body.AcceptEvent();
        }
    }

    private static void AcceptMenuClick(Control menu, InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            menu.AcceptEvent();
        }
    }

    private void HideMenuOnOutsideInput(Control menu, Control opener, InputEvent inputEvent)
    {
        if (!menu.Visible)
        {
            return;
        }

        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            GetViewport().SetInputAsHandled();
            menu.Hide();
        }
        else if (inputEvent is InputEventMouseButton { Pressed: true } click
                 && !opener.GetGlobalRect().HasPoint(click.Position) && IsOutsideMenuClick(menu, click))
        {
            menu.Hide();
        }
    }

    private bool IsOutsideMenuClick(Control menu, InputEventMouseButton click)
    {
        if (click.ButtonIndex is not (MouseButton.Left or MouseButton.Right or MouseButton.Middle)
            || menu.GetGlobalRect().HasPoint(click.Position))
        {
            return false;
        }

        if (GetViewport().FindHoveredBlockingControl() == null)
        {
            GetViewport().SetInputAsHandled();
        }

        return true;
    }

    private bool IsPointerOnPanel()
    {
        var hovered = GetViewport().GuiGetHoveredControl();

        return hovered != null && IsAncestorOf(hovered);
    }

    private void ApplyActiveState()
    {
        var isResizable = _isActive && !_isClickThrough;

        Frame.MouseBehaviorRecursive = _isClickThrough
            ? MouseBehaviorRecursiveEnum.Disabled
            : MouseBehaviorRecursiveEnum.Inherited;
        InputRow.MouseBehaviorRecursive = _isClickThrough
            ? MouseBehaviorRecursiveEnum.Enabled
            : MouseBehaviorRecursiveEnum.Inherited;
        TopEdge.Visible = isResizable;
        RightEdge.Visible = isResizable;
        Corner.Visible = isResizable;

        if (!_isActive)
        {
            _isScrolledToBottom = true;
            MessageScroll.ScrollVertical = (int)MessageScroll.GetVScrollBar().MaxValue;
        }
    }

    private void CopyInputRowLook()
    {
        InputRow.RemoveThemeStyleboxOverride(PanelStyleName);

        var box = (StyleBoxFlat)InputRow.GetThemeStylebox(PanelStyleName).Duplicate();

        _inputRowLook = new InputRowLook(box, box.BgColor, box.BorderColor, box.CornerRadiusBottomLeft);
        InputRow.AddThemeStyleboxOverride(PanelStyleName, box);
        ApplyChromeAlpha();
    }

    private void ApplyChromeAlpha()
    {
        var color = new Color(Colors.White, _chromeAlpha);

        Frame.SelfModulate = color;
        Body.SelfModulate = color;
        TabRow.Modulate = color;
        MessageScroll.GetVScrollBar().Modulate = color;

        if (_inputRowLook is { } look)
        {
            var topRadius = Mathf.RoundToInt(look.Radius * (1f - _chromeAlpha));

            look.Box.BorderColor = look.Background.Lerp(look.Divider, _chromeAlpha);
            look.Box.CornerRadiusTopLeft = topRadius;
            look.Box.CornerRadiusTopRight = topRadius;
        }
    }

    private void FadeLines(bool isEachLine)
    {
        for (var index = Messages.GetChildCount() - 1; index >= 0; index--)
        {
            var label = Messages.GetChild<ChatMessageLabel>(index);
            var age = _clock - label.ShownAt;
            var alpha = Math.Max(_chromeAlpha, FindLineAlpha(age));

            if (label.Modulate.A != alpha)
            {
                label.Modulate = new Color(Colors.White, alpha);
            }

            if (!isEachLine && age >= LineShowSeconds + LineFadeSeconds)
            {
                break;
            }
        }
    }

    private void HandleEdgeInput(Control edge, InputEvent received, Vector2 axes)
    {
        if (received is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
        {
            if (button.Pressed)
            {
                _resizeStart = new ResizeStart(Size, GetGlobalMousePosition());
            }
            else if (_resizeStart != null)
            {
                _resizeStart = null;
                _settings.ChangeChatPanelSize((Vector2I)Size.Round());
            }

            edge.AcceptEvent();
        }
        else if (received is InputEventMouseMotion && _resizeStart is { } start)
        {
            ChangeSize((Vector2I)(start.Size + ((GetGlobalMousePosition() - start.MousePosition) * axes)).Round());
            edge.AcceptEvent();
        }
    }

    private void ChangeSize(Vector2I size)
    {
        var clamped = size.Clamp(SmallestSize, LargestSize);

        OffsetRight = OffsetLeft + clamped.X;
        OffsetTop = OffsetBottom - clamped.Y;
    }

    private void Submit(string text)
    {
        switch (_chat.Submit(EmoticonCharacter.RestoreCodes(text), _playerLevel))
        {
            case OutgoingChatMessage { Target.PlayerName: { } targetName } message:
                SetInputText(string.Empty);
                EmitSignal(SignalName.PrivateMessageSendRequested, targetName, message.Text);

                break;
            case SelectedPrivateMessageTab:
                SetInputText(string.Empty);
                Refresh();

                break;
            case OutgoingChatMessage message:
                SetInputText(string.Empty);
                EmitSignal(SignalName.SendRequested, Variant.From(message.Target.Channel), message.Text);

                break;
            case ChannelLevelError error:
                _systemFeed.Write(new LocalizedText(ChannelLevelKey, new Dictionary<string, object>
                {
                    ["channel"] = _localizer.Text(ChannelKeys[error.Channel]),
                    ["level"] = error.RequiredLevel
                }));

                break;
        }

        _inputHistoryIndex = _chat.InputHistory.Count;
        ApplySendTarget();

        if (string.IsNullOrWhiteSpace(text))
        {
            InputEdit.ReleaseFocus();
        }
    }

    private void HandleInputKey(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed(InputActionName.Cancel))
        {
            InputEdit.ReleaseFocus();
        }
        else if (InputEdit.HasSelection()
                 && inputEvent.IsActionPressed(InputActionName.Copy, allowEcho: true, exactMatch: true))
        {
            CopyWithCodes(LineEdit.MenuItems.Copy);
        }
        else if (InputEdit.HasSelection()
                 && inputEvent.IsActionPressed(InputActionName.Cut, allowEcho: true, exactMatch: true))
        {
            CopyWithCodes(LineEdit.MenuItems.Cut);
        }
        else if (inputEvent.IsActionPressed(InputActionName.Up, allowEcho: true))
        {
            SetInputFromHistory(-1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.Down, allowEcho: true))
        {
            SetInputFromHistory(1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.PageUp, allowEcho: true))
        {
            ScrollByPages(-1);
        }
        else if (inputEvent.IsActionPressed(InputActionName.PageDown, allowEcho: true))
        {
            ScrollByPages(1);
        }
        else
        {
            return;
        }

        InputEdit.AcceptEvent();
    }

    private void SetInputFromHistory(int step)
    {
        var inputHistory = _chat.InputHistory;

        if (_inputHistoryIndex >= inputHistory.Count)
        {
            _draft = InputEdit.Text;
        }

        _inputHistoryIndex = Math.Clamp(_inputHistoryIndex + step, 0, inputHistory.Count);

        var text = _inputHistoryIndex < inputHistory.Count ? inputHistory[_inputHistoryIndex] : _draft;

        SetInputText(text);
    }

    private void SetInputText(string textWithCodes)
    {
        InputEdit.Text = EmoticonCharacter.ReplaceCodes(textWithCodes);
        InputEdit.CaretColumn = InputEdit.Text.Length;
        ApplyInputText(InputEdit.Text);
    }

    private void ScrollByPages(int pages)
    {
        var scrollBar = MessageScroll.GetVScrollBar();

        scrollBar.Value += pages * scrollBar.Page;
    }

    private record TabButton(ChatTab Tab, Button Button);

    private record ResizeStart(Vector2 Size, Vector2 MousePosition);

    private record InputRowLook(StyleBoxFlat Box, Color Background, Color Divider, int Radius);

    private record InputEmoticonFont(PictureFontLayout Layout, FontFile File);
}
