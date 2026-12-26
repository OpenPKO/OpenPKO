using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Features.Chat;

public class ChatLog
{
    public const int LongestTextLength = 100;

    public const int ChannelLevel = 10;

    public const int LongestPlayerNameLength = 16;

    private const char PrivateMessagePrefix = '@';

    private const int ChannelMessageLimit = 200;

    private const int InputHistoryLimit = 10;

    private static readonly ChatChannel[] PossibleSendChannels =
    [
        ChatChannel.Local, ChatChannel.Party, ChatChannel.Guild, ChatChannel.World, ChatChannel.Trade
    ];

    private static readonly ChannelChatTab[] ChannelTabs = [ChatTab.Party, ChatTab.Guild, ChatTab.System];

    private static readonly HashSet<ChatChannel> MembershipChannels = [ChatChannel.Party, ChatChannel.Guild];

    private static readonly HashSet<ChatChannel> HighlightChannels =
    [
        ChatChannel.Local, ChatChannel.Party, ChatChannel.Guild, ChatChannel.World, ChatChannel.Trade
    ];

    private static readonly HashSet<ChatChannel> LevelLimitedChannels = [ChatChannel.World, ChatChannel.Trade];

    private readonly string _ownName;

    private readonly BlockList _blockList;

    private readonly Regex _ownNameWord;

    private readonly List<ChatMessage> _messages = [];

    private readonly List<string> _inputHistory = [];

    private readonly HashSet<ChatTab> _unreadTabs = [];

    private readonly List<PrivateMessageChatTab> _privateMessageTabs = [];

    private readonly List<PrivateMessageChatTab> _privateMessageTabsByActivity = [];

    private readonly HashSet<ChatChannel> _joinedChannels = [];

    private List<ChatTab> _tabs = [];

    public ChatLog(string ownName, BlockList blockList)
    {
        _ownName = ownName;
        _blockList = blockList;
        _ownNameWord = new Regex($@"(?<!\w){Regex.Escape(ownName)}(?!\w)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        ListSendChannels();
        ListTabs();
    }

    public event Action? MessageAdded;

    public event Action? TabsChanged;

    public static IReadOnlyDictionary<ChatChannel, char> Prefixes { get; } = new Dictionary<ChatChannel, char>
    {
        [ChatChannel.World] = '*',
        [ChatChannel.Trade] = '^',
        [ChatChannel.Party] = '!',
        [ChatChannel.Guild] = '%'
    };

    public IReadOnlyList<ChatMessage> Messages => _messages;

    public IReadOnlyList<string> InputHistory => _inputHistory;

    public IReadOnlyList<ChatTab> Tabs => _tabs;

    public ChatTab SelectedTab { get; private set; } = ChatTab.All;

    public IReadOnlyList<PrivateMessageChatTab> RankedPrivateMessageTabs =>
        [.. _privateMessageTabsByActivity.OrderByDescending(IsUnread)];

    public IReadOnlyList<ChatChannel> SendChannels { get; private set; } = [];

    public ChatChannel SendChannel { get; private set; } = ChatChannel.Local;

    public void Select(ChatTab tab)
    {
        if (!_tabs.Contains(tab))
        {
            throw new ArgumentException($"{tab} is not a tab of the chat", nameof(tab));
        }

        SelectedTab = tab;
        _unreadTabs.Remove(tab);
    }

    public bool IsUnread(ChatTab tab)
    {
        return _unreadTabs.Contains(tab);
    }

    public void ChangeParty(bool isInParty)
    {
        ChangeMembership(ChatChannel.Party, isInParty);
    }

    public void ChangeGuild(bool isInGuild)
    {
        ChangeMembership(ChatChannel.Guild, isInGuild);
    }

    public void ChooseSendChannel(ChatChannel channel)
    {
        if (!SendChannels.Contains(channel))
        {
            throw new ArgumentException($"{channel} is not a send channel of the chat", nameof(channel));
        }

        SendChannel = channel;
    }

    public void OpenPrivateMessageTab(string playerName)
    {
        var tab = new PrivateMessageChatTab(playerName);

        RecordActivity(tab);
        Select(tab);
    }

    public void Close(PrivateMessageChatTab tab)
    {
        if (!_privateMessageTabs.Remove(tab))
        {
            throw new ArgumentException($"{tab} is not a tab of the chat", nameof(tab));
        }

        _privateMessageTabsByActivity.Remove(tab);
        ListTabs();
    }

    public bool IsOwn(ChatMessage message)
    {
        return message.SenderName == _ownName;
    }

    public string? FindReplyName(ChatMessage message)
    {
        if (message is PrivateChatMessage privateMessage)
        {
            return FindOtherPlayerName(privateMessage);
        }

        return IsOwn(message) ? null : message.SenderName;
    }

    public string WriteReply(string text, string playerName)
    {
        var input = ReadInput(text);

        return $"{PrivateMessagePrefix}{playerName} {(input.HasPrefix ? input.Text : text)}";
    }

    public bool IsHighlighted(ChatMessage message)
    {
        return HighlightChannels.Contains(message.Channel) && message.SenderName != _ownName
            && _ownNameWord.IsMatch(message.Text);
    }

    public IReadOnlyList<ChatMessage> FindMessages(ChatTab tab)
    {
        return [.. _messages.Where(tab.Includes)];
    }

    public ChatInput ReadInput(string text)
    {
        if (FindPrivateMessageInput(text) is { } privateMessageInput)
        {
            return privateMessageInput;
        }

        if (SelectedTab.FixedTarget is { } fixedTarget)
        {
            return new ChatInput(fixedTarget, text, false);
        }

        if (text.Length > 0 && FindPrefixTarget(text[0]) is { } prefixTarget)
        {
            return new ChatInput(prefixTarget, text[1..], true);
        }

        return new ChatInput(new ChatTarget(SendChannel), text, false);
    }

    public ChatSendAttempt? Submit(string text, int level)
    {
        var input = ReadInput(text);

        if (text.Length > LongestTextLength || input.Target.PlayerName?.Length > LongestPlayerNameLength)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(input.Text))
        {
            if (input is not { HasPrefix: true, Target.PlayerName: { } playerName })
            {
                return null;
            }

            var tab = new PrivateMessageChatTab(playerName);

            if (!_privateMessageTabs.Contains(tab))
            {
                return null;
            }

            Select(tab);

            return new SelectedPrivateMessageTab(tab);
        }

        if (LevelLimitedChannels.Contains(input.Target.Channel) && level < ChannelLevel)
        {
            return new ChannelLevelError(input.Target.Channel, ChannelLevel);
        }

        _inputHistory.Add(input.Text);

        if (_inputHistory.Count > InputHistoryLimit)
        {
            _inputHistory.RemoveAt(0);
        }

        return new OutgoingChatMessage(input.Target, input.Text);
    }

    public bool Add(ChatMessage message)
    {
        if (IsBlocked(message))
        {
            return false;
        }

        _messages.Add(message);

        if (message is PrivateChatMessage privateMessage && FindOtherPlayerName(privateMessage) is { } otherPlayerName)
        {
            RecordActivity(new PrivateMessageChatTab(otherPlayerName));
        }

        if (_messages.Count(kept => kept.Channel == message.Channel) > ChannelMessageLimit)
        {
            _messages.RemoveAt(_messages.FindIndex(kept => kept.Channel == message.Channel));
        }

        if (!SelectedTab.Includes(message))
        {
            _unreadTabs.UnionWith(_tabs.Where(tab => tab != ChatTab.All && tab.Includes(message)));
        }

        MessageAdded?.Invoke();

        return true;
    }

    private static ChatInput? FindPrivateMessageInput(string text)
    {
        if (!text.StartsWith(PrivateMessagePrefix))
        {
            return null;
        }

        var nameEnd = text.IndexOf(' ', StringComparison.Ordinal);
        var playerName = nameEnd < 0 ? text[1..] : text[1..nameEnd];

        return playerName.Length == 0
            ? null
            : new ChatInput(new ChatTarget(ChatChannel.PrivateMessage, playerName),
                nameEnd < 0 ? string.Empty : text[(nameEnd + 1)..], true);
    }

    private bool IsBlocked(ChatMessage message)
    {
        return message.SenderName is { } senderName && !IsOwn(message) && _blockList.Contains(senderName);
    }

    private string? FindOtherPlayerName(PrivateChatMessage message)
    {
        var otherPlayerName = IsOwn(message) ? message.TargetName : message.SenderName;

        return otherPlayerName == _ownName ? null : otherPlayerName;
    }

    private void RecordActivity(PrivateMessageChatTab tab)
    {
        _privateMessageTabsByActivity.Remove(tab);
        _privateMessageTabsByActivity.Insert(0, tab);

        if (!_privateMessageTabs.Contains(tab))
        {
            _privateMessageTabs.Add(tab);
            ListTabs();
        }
    }

    private ChatTarget? FindPrefixTarget(char prefix)
    {
        foreach (var (channel, channelPrefix) in Prefixes)
        {
            if (channelPrefix == prefix && SendChannels.Contains(channel))
            {
                return new ChatTarget(channel);
            }
        }

        return null;
    }

    private bool IsOpen(ChatChannel channel)
    {
        return !MembershipChannels.Contains(channel) || _joinedChannels.Contains(channel);
    }

    private void ChangeMembership(ChatChannel channel, bool isMember)
    {
        if (isMember)
        {
            _joinedChannels.Add(channel);
        }
        else
        {
            _joinedChannels.Remove(channel);
        }

        ListSendChannels();
        ListTabs();
    }

    private void ListSendChannels()
    {
        SendChannels = [.. PossibleSendChannels.Where(IsOpen)];

        if (!SendChannels.Contains(SendChannel))
        {
            SendChannel = ChatChannel.Local;
        }
    }

    private void ListTabs()
    {
        _tabs = [ChatTab.All, .. ChannelTabs.Where(tab => IsOpen(tab.Channel)), .. _privateMessageTabs];

        if (!_tabs.Contains(SelectedTab))
        {
            SelectedTab = ChatTab.All;
        }

        _unreadTabs.IntersectWith(_tabs);
        TabsChanged?.Invoke();
    }
}
