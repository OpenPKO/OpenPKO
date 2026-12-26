using System.IO;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Messages.Chat;

namespace OpenPKO.Client.Tests.Features.Chat;

public class ChatLogTests
{
    private const string OwnName = "Xena";

    private const int Level = 10;

    private static readonly ChatTarget Local = new(ChatChannel.Local);

    private static readonly ChatTarget Party = new(ChatChannel.Party);

    private static readonly ChatTarget Guild = new(ChatChannel.Guild);

    private static readonly ChatTarget World = new(ChatChannel.World);

    private static readonly ChatTarget Trade = new(ChatChannel.Trade);

    private static readonly ChatMessage PartyMessage = new ChannelChatMessage(ChatChannel.Party, "Coral", "meet at 1843, 1717");

    private static readonly ChatMessage GuildMessage = new ChannelChatMessage(ChatChannel.Guild, "Coral", "guild meeting at 21:00");

    private static readonly ChatMessage SystemMessage = new SystemChatMessage("Coral is online.");

    private static readonly PrivateMessageChatTab CoralTab = new("Coral");

    private static readonly PrivateMessageChatTab MarlinTab = new("Marlin");

    private static readonly ChatTarget ToCoral = new(ChatChannel.PrivateMessage, "Coral");

    private string _blockListFolderPath;

    private BlockList _blockList;

    private ChatLog _chat;

    [SetUp]
    public void CreateChat()
    {
        _blockListFolderPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        _blockList = new BlockList(Path.Combine(_blockListFolderPath, BlockList.FileName));
        _chat = new ChatLog(OwnName, _blockList);
    }

    [TearDown]
    public void RemoveBlockListFolder()
    {
        if (Directory.Exists(_blockListFolderPath))
        {
            Directory.Delete(_blockListFolderPath, true);
        }
    }

    [Test]
    public void A_submitted_text_is_the_newest_text_of_the_input_history()
    {
        Assert.That(_chat.Submit("&make 481,1", Level), Is.EqualTo(new OutgoingChatMessage(Local, "&make 481,1")));
        Assert.That(_chat.InputHistory, Is.EqualTo(new[] { "&make 481,1" }));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void An_empty_text_or_a_text_of_only_spaces_is_not_submitted(string text)
    {
        Assert.That(_chat.Submit(text, Level), Is.Null);
        Assert.That(_chat.InputHistory, Is.Empty);
    }

    [Test]
    public void The_input_history_keeps_the_last_10_submitted_texts()
    {
        for (var number = 1; number <= 11; number++)
        {
            _chat.Submit($"text {number}", Level);
        }

        Assert.That(_chat.InputHistory, Has.Count.EqualTo(10));
        Assert.That(_chat.InputHistory[0], Is.EqualTo("text 2"));
        Assert.That(_chat.InputHistory[^1], Is.EqualTo("text 11"));
    }

    [Test]
    public void An_added_message_is_the_newest_message()
    {
        _chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", "anyone going to Behemoth's Lair?"));

        Assert.That(_chat.Messages,
            Is.EqualTo(new[] { new ChannelChatMessage(ChatChannel.Local, "Coral", "anyone going to Behemoth's Lair?") }));
    }

    [Test]
    public void An_added_message_raises_the_message_event()
    {
        var addedCount = 0;
        _chat.MessageAdded += () => addedCount++;

        _chat.Add(SystemMessage);

        Assert.That(addedCount, Is.EqualTo(1));
    }

    [Test]
    public void A_dropped_message_raises_no_message_event()
    {
        var addedCount = 0;
        _blockList.Block("Coral");
        _chat.MessageAdded += () => addedCount++;

        _chat.Add(PartyMessage);

        Assert.That(addedCount, Is.Zero);
    }

    [Test]
    public void A_party_change_and_a_guild_change_raise_the_tab_event()
    {
        var changedCount = 0;
        _chat.TabsChanged += () => changedCount++;

        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);
        _chat.ChangeParty(false);
        _chat.ChangeGuild(false);

        Assert.That(changedCount, Is.EqualTo(4));
    }

    [Test]
    public void The_local_channel_keeps_its_last_200_messages()
    {
        for (var number = 1; number <= 201; number++)
        {
            _chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", $"message {number}"));
        }

        Assert.That(_chat.Messages, Has.Count.EqualTo(200));
        Assert.That(_chat.Messages[0].Text, Is.EqualTo("message 2"));
        Assert.That(_chat.Messages[^1].Text, Is.EqualTo("message 201"));
    }

    [Test]
    public void A_new_chat_has_the_all_and_system_tabs_with_all_selected()
    {
        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void A_selected_tab_is_the_selected_tab_of_the_chat()
    {
        _chat.Select(ChatTab.System);

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.System));
    }

    [Test]
    public void A_tab_that_the_chat_does_not_have_cannot_be_selected()
    {
        Assert.That(() => _chat.Select(new ChannelChatTab(ChatChannel.Local)), Throws.ArgumentException);
        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void A_system_message_is_in_the_all_tab_and_in_the_system_tab()
    {
        var systemMessage = new SystemChatMessage("The treasure is at 2024, 2779");

        _chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", "hi"));
        _chat.Add(systemMessage);

        Assert.That(_chat.FindMessages(ChatTab.All), Has.Count.EqualTo(2).And.Contains(systemMessage));
        Assert.That(_chat.FindMessages(ChatTab.System), Is.EqualTo(new[] { systemMessage }));
    }

    [Test]
    public void The_system_channel_keeps_its_last_200_messages_apart_from_the_local_channel()
    {
        _chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", "hi"));

        for (var number = 1; number <= 201; number++)
        {
            _chat.Add(new SystemChatMessage($"message {number}"));
        }

        var systemMessages = _chat.FindMessages(ChatTab.System);

        Assert.That(systemMessages, Has.Count.EqualTo(200));
        Assert.That(systemMessages[0].Text, Is.EqualTo("message 2"));
        Assert.That(_chat.Messages[0], Is.EqualTo(new ChannelChatMessage(ChatChannel.Local, "Coral", "hi")));
    }

    [TestCase("xena come")]
    [TestCase("Xena, wts sword?")]
    [TestCase("meet me at the gate XENA")]
    public void A_message_that_holds_the_own_name_as_a_full_word_in_any_case_is_highlighted(string text)
    {
        Assert.That(_chat.IsHighlighted(new ChannelChatMessage(ChatChannel.Local, "Coral", text)), Is.True);
    }

    [TestCase("Xenas sword is mine")]
    [TestCase("ask Lexena")]
    [TestCase("Xena2 is here")]
    [TestCase("no names here")]
    public void A_message_that_holds_the_own_name_only_inside_a_word_is_not_highlighted(string text)
    {
        Assert.That(_chat.IsHighlighted(new ChannelChatMessage(ChatChannel.Local, "Coral", text)), Is.False);
    }

    [TestCase(ChatChannel.Local)]
    [TestCase(ChatChannel.Party)]
    [TestCase(ChatChannel.Guild)]
    [TestCase(ChatChannel.World)]
    [TestCase(ChatChannel.Trade)]
    public void A_message_from_a_different_player_on_a_public_channel_can_be_highlighted(ChatChannel channel)
    {
        Assert.That(_chat.IsHighlighted(new ChannelChatMessage(channel, "Coral", "xena come")), Is.True);
    }

    [Test]
    public void The_own_message_is_not_highlighted()
    {
        Assert.That(_chat.IsHighlighted(new ChannelChatMessage(ChatChannel.Local, OwnName, "Xena is here")), Is.False);
    }

    [Test]
    public void A_private_message_is_not_highlighted()
    {
        Assert.That(_chat.IsHighlighted(new PrivateChatMessage("Coral", OwnName, "xena come")), Is.False);
    }

    [Test]
    public void A_system_message_is_not_highlighted()
    {
        Assert.That(_chat.IsHighlighted(new SystemChatMessage("Xena is online.")), Is.False);
    }

    [Test]
    public void With_a_party_and_a_guild_the_tabs_are_all_party_guild_and_system()
    {
        _chat.ChangeGuild(true);
        _chat.ChangeParty(true);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.Party, ChatTab.Guild, ChatTab.System }));
    }

    [Test]
    public void With_a_party_and_no_guild_the_tabs_are_all_party_and_system()
    {
        _chat.ChangeParty(true);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.Party, ChatTab.System }));
    }

    [Test]
    public void With_a_guild_and_no_party_the_tabs_are_all_guild_and_system()
    {
        _chat.ChangeGuild(true);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.Guild, ChatTab.System }));
    }

    [Test]
    public void A_party_tab_is_equal_to_each_other_party_tab()
    {
        _chat.ChangeParty(true);

        _chat.Select(new ChannelChatTab(ChatChannel.Party));

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.Party));
    }

    [Test]
    public void When_the_party_ends_its_tab_goes_away()
    {
        _chat.ChangeParty(true);

        _chat.ChangeParty(false);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
    }

    [Test]
    public void When_the_party_ends_while_its_tab_is_selected_all_becomes_selected()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);

        _chat.ChangeParty(false);

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void When_the_guild_ends_while_its_tab_is_selected_all_becomes_selected()
    {
        _chat.ChangeGuild(true);
        _chat.Select(ChatTab.Guild);

        _chat.ChangeGuild(false);

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void When_the_party_ends_another_selected_tab_stays_selected()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.System);

        _chat.ChangeParty(false);

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.System));
    }

    [Test]
    public void The_send_channel_starts_at_local()
    {
        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Local));
    }

    [Test]
    public void With_no_membership_the_send_channels_are_local_world_and_trade()
    {
        Assert.That(_chat.SendChannels,
            Is.EqualTo(new[] { ChatChannel.Local, ChatChannel.World, ChatChannel.Trade }));
    }

    [Test]
    public void With_a_party_and_a_guild_the_send_channels_are_local_party_guild_world_and_trade()
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);

        Assert.That(_chat.SendChannels, Is.EqualTo(new[]
        {
            ChatChannel.Local, ChatChannel.Party, ChatChannel.Guild, ChatChannel.World, ChatChannel.Trade
        }));
    }

    [Test]
    public void A_chosen_send_channel_is_the_target_of_a_plain_text_on_all()
    {
        _chat.ChooseSendChannel(ChatChannel.World);

        Assert.That(_chat.Submit("LF party", Level), Is.EqualTo(new OutgoingChatMessage(World, "LF party")));
    }

    [Test]
    public void A_channel_that_is_not_a_send_channel_cannot_be_chosen()
    {
        Assert.That(() => _chat.ChooseSendChannel(ChatChannel.Party), Throws.ArgumentException);
        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Local));
    }

    [Test]
    public void The_send_channel_stays_when_the_player_changes_tab()
    {
        _chat.ChangeParty(true);
        _chat.ChooseSendChannel(ChatChannel.Trade);

        _chat.Select(ChatTab.Party);
        _chat.Select(ChatTab.System);

        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Trade));
    }

    [Test]
    public void When_the_party_ends_a_send_channel_of_party_goes_back_to_local()
    {
        _chat.ChangeParty(true);
        _chat.ChooseSendChannel(ChatChannel.Party);

        _chat.ChangeParty(false);

        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Local));
    }

    [Test]
    public void When_the_guild_ends_a_send_channel_of_guild_goes_back_to_local()
    {
        _chat.ChangeGuild(true);
        _chat.ChooseSendChannel(ChatChannel.Guild);

        _chat.ChangeGuild(false);

        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Local));
    }

    [Test]
    public void The_party_tab_sends_to_party_whatever_the_send_channel_is()
    {
        _chat.ChangeParty(true);
        _chat.ChooseSendChannel(ChatChannel.World);
        _chat.Select(ChatTab.Party);

        Assert.That(_chat.Submit("hi", Level), Is.EqualTo(new OutgoingChatMessage(Party, "hi")));
    }

    [Test]
    public void The_all_and_system_tabs_have_no_fixed_target_and_the_party_and_guild_tabs_have_their_channel()
    {
        Assert.That(ChatTab.All.FixedTarget, Is.Null);
        Assert.That(ChatTab.System.FixedTarget, Is.Null);
        Assert.That(ChatTab.Party.FixedTarget, Is.EqualTo(Party));
        Assert.That(ChatTab.Guild.FixedTarget, Is.EqualTo(Guild));
    }

    [TestCase(ChatChannel.Local)]
    [TestCase(ChatChannel.World)]
    [TestCase(ChatChannel.Trade)]
    public void A_channel_tab_of_a_channel_other_than_party_or_guild_has_no_fixed_target(ChatChannel channel)
    {
        Assert.That(new ChannelChatTab(channel).FixedTarget, Is.Null);
    }

    [TestCase("*LF party", ChatChannel.World)]
    [TestCase("^S> Elven Fruit", ChatChannel.Trade)]
    [TestCase("!meet at the gate", ChatChannel.Party)]
    [TestCase("%guild meeting", ChatChannel.Guild)]
    public void A_prefix_at_position_0_on_all_sends_the_text_after_it_to_its_channel(string text,
        ChatChannel channel)
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);

        Assert.That(_chat.Submit(text, Level), Is.EqualTo(new OutgoingChatMessage(new ChatTarget(channel), text[1..])));
    }

    [Test]
    public void A_prefix_on_the_system_tab_sends_to_its_channel()
    {
        _chat.Select(ChatTab.System);

        Assert.That(_chat.Submit("*LF party", Level), Is.EqualTo(new OutgoingChatMessage(World, "LF party")));
    }

    [TestCase("*LF party")]
    [TestCase("^S> Elven Fruit")]
    [TestCase("!meet at the gate")]
    [TestCase("%guild meeting")]
    public void A_prefix_on_the_party_tab_is_plain_text(string text)
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);
        _chat.Select(ChatTab.Party);

        Assert.That(_chat.Submit(text, Level), Is.EqualTo(new OutgoingChatMessage(Party, text)));
    }

    [Test]
    public void A_prefix_after_position_0_is_plain_text()
    {
        Assert.That(_chat.Submit(" *LF party", Level), Is.EqualTo(new OutgoingChatMessage(Local, " *LF party")));
    }

    [Test]
    public void A_party_prefix_with_no_party_is_plain_text_to_the_send_channel()
    {
        _chat.ChooseSendChannel(ChatChannel.Trade);

        Assert.That(_chat.Submit("!meet at the gate", Level),
            Is.EqualTo(new OutgoingChatMessage(Trade, "!meet at the gate")));
    }

    [Test]
    public void A_guild_prefix_with_no_guild_is_plain_text_to_the_send_channel()
    {
        Assert.That(_chat.Submit("%guild meeting", Level),
            Is.EqualTo(new OutgoingChatMessage(Local, "%guild meeting")));
    }

    [TestCase("*")]
    [TestCase("*   ")]
    public void A_prefix_with_no_text_sends_nothing(string text)
    {
        Assert.That(_chat.Submit(text, Level), Is.Null);
        Assert.That(_chat.InputHistory, Is.Empty);
    }

    [Test]
    public void The_input_history_keeps_the_text_without_the_prefix_and_the_send_channel_does_not_change()
    {
        _chat.Submit("*LF party", Level);

        Assert.That(_chat.InputHistory, Is.EqualTo(new[] { "LF party" }));
        Assert.That(_chat.SendChannel, Is.EqualTo(ChatChannel.Local));
    }

    [Test]
    public void A_prefix_shows_its_channel_while_it_is_at_position_0()
    {
        Assert.That(_chat.ReadInput("*"), Is.EqualTo(new ChatInput(World, string.Empty, true)));
        Assert.That(_chat.ReadInput("hi"), Is.EqualTo(new ChatInput(Local, "hi", false)));
    }

    [Test]
    public void The_prefix_counts_in_the_100_characters_of_the_input()
    {
        var text = new string('a', ChatLog.LongestTextLength - 1);

        Assert.That(_chat.Submit("*" + text, Level), Is.EqualTo(new OutgoingChatMessage(World, text)));
        Assert.That(_chat.Submit("*" + text + "a", Level), Is.Null);
    }

    [TestCase(ChatChannel.World)]
    [TestCase(ChatChannel.Trade)]
    public void A_send_to_world_or_trade_below_level_10_is_stopped_and_not_kept(ChatChannel channel)
    {
        _chat.ChooseSendChannel(channel);

        Assert.That(_chat.Submit("LF party", 9), Is.EqualTo(new ChannelLevelError(channel, 10)));
        Assert.That(_chat.InputHistory, Is.Empty);
    }

    [Test]
    public void A_world_prefix_below_level_10_is_stopped()
    {
        Assert.That(_chat.Submit("*LF party", 9), Is.EqualTo(new ChannelLevelError(ChatChannel.World, 10)));
    }

    [Test]
    public void A_send_to_world_at_level_10_is_sent()
    {
        _chat.ChooseSendChannel(ChatChannel.World);

        Assert.That(_chat.Submit("LF party", 10), Is.EqualTo(new OutgoingChatMessage(World, "LF party")));
    }

    [Test]
    public void A_send_to_local_below_level_10_is_sent()
    {
        Assert.That(_chat.Submit("hi", 1), Is.EqualTo(new OutgoingChatMessage(Local, "hi")));
    }

    [Test]
    public void While_all_is_selected_no_tab_gets_an_unread_marker()
    {
        _chat.ChangeParty(true);

        _chat.Add(PartyMessage);
        _chat.Add(SystemMessage);

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.Empty);
    }

    [Test]
    public void While_party_is_selected_a_system_message_gives_the_system_tab_a_marker_and_all_none()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);

        _chat.Add(SystemMessage);

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.EqualTo(new[] { ChatTab.System }));
    }

    [Test]
    public void While_party_is_selected_a_party_message_gives_no_marker()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);

        _chat.Add(PartyMessage);

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.Empty);
    }

    [Test]
    public void While_system_is_selected_a_party_and_a_guild_message_give_their_tabs_a_marker_and_all_none()
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);
        _chat.Select(ChatTab.System);

        _chat.Add(PartyMessage);
        _chat.Add(GuildMessage);

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.EqualTo(new[] { ChatTab.Party, ChatTab.Guild }));
    }

    [TestCase(ChatChannel.Local)]
    [TestCase(ChatChannel.World)]
    [TestCase(ChatChannel.Trade)]
    public void A_message_of_a_channel_with_no_tab_gives_no_marker(ChatChannel channel)
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);
        _chat.Select(ChatTab.System);

        _chat.Add(new ChannelChatMessage(channel, "Coral", "hi"));

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.Empty);
    }

    [Test]
    public void A_tab_loses_its_marker_when_the_player_selects_it()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);
        _chat.Add(SystemMessage);

        _chat.Select(ChatTab.System);

        Assert.That(_chat.IsUnread(ChatTab.System), Is.False);
    }

    [Test]
    public void A_new_party_does_not_start_with_the_marker_of_the_old_party()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.System);
        _chat.Add(PartyMessage);

        _chat.ChangeParty(false);
        _chat.ChangeParty(true);

        Assert.That(_chat.IsUnread(ChatTab.Party), Is.False);
    }

    [Test]
    public void A_private_message_from_a_player_goes_to_the_tab_of_the_sender()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "do you still need the fruit?"));

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System, CoralTab }));
        Assert.That(_chat.FindMessages(CoralTab).Single().Text, Is.EqualTo("do you still need the fruit?"));
    }

    [Test]
    public void An_own_private_message_goes_to_the_tab_of_the_target()
    {
        _chat.Add(new PrivateChatMessage(OwnName, "Coral", "yes, 20 of them"));

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System, CoralTab }));
        Assert.That(_chat.FindMessages(CoralTab).Single().Text, Is.EqualTo("yes, 20 of them"));
    }

    [TestCase(ChatChannel.System)]
    [TestCase(ChatChannel.PrivateMessage)]
    public void A_channel_message_refuses_a_channel_that_has_its_own_message_type(ChatChannel channel)
    {
        Assert.That(() => new ChannelChatMessage(channel, "Coral", "hi"), Throws.ArgumentException);
    }

    [Test]
    public void A_private_message_to_the_own_character_makes_no_tab_and_has_no_reply_name()
    {
        var message = new PrivateChatMessage(OwnName, OwnName, "note to self");

        _chat.Add(message);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.FindMessages(ChatTab.All), Is.EqualTo(new[] { message }));
        Assert.That(_chat.FindReplyName(message), Is.Null);
    }

    [Test]
    public void A_private_message_shows_in_all_and_in_the_tab_of_the_other_player_only()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage("Marlin", OwnName, "hello"));

        Assert.That(_chat.FindMessages(ChatTab.All).Select(message => message.Text), Is.EqualTo(new[] { "hi", "hello" }));
        Assert.That(_chat.FindMessages(CoralTab).Select(message => message.Text), Is.EqualTo(new[] { "hi" }));
        Assert.That(_chat.FindMessages(ChatTab.System), Is.Empty);
    }

    [Test]
    public void A_private_message_makes_the_tab_of_the_other_player_at_the_end_of_the_tab_row_and_not_selected()
    {
        _chat.ChangeParty(true);
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage(OwnName, "Marlin", "hello"));
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "again"));

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.Party, ChatTab.System, CoralTab, MarlinTab }));
        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void The_private_message_channel_keeps_200_messages_for_all_players_together()
    {
        for (var number = 1; number <= 201; number++)
        {
            _chat.Add(new PrivateChatMessage(number % 2 == 0 ? "Coral" : "Marlin", OwnName, $"message {number}"));
        }

        Assert.That(_chat.Messages, Has.Count.EqualTo(200));
        Assert.That(_chat.Messages[0].Text, Is.EqualTo("message 2"));
    }

    [Test]
    public void A_close_removes_only_the_tab_and_keeps_its_messages_in_all()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));

        _chat.Close(CoralTab);

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.FindMessages(ChatTab.All).Single().Text, Is.EqualTo("hi"));
    }

    [Test]
    public void A_close_of_the_selected_tab_selects_all()
    {
        _chat.OpenPrivateMessageTab("Coral");

        _chat.Close(CoralTab);

        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void A_new_message_makes_a_closed_tab_again_with_its_older_messages()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Close(CoralTab);

        _chat.Add(new PrivateChatMessage(OwnName, "Coral", "still there?"));

        Assert.That(_chat.Tabs, Does.Contain(CoralTab));
        Assert.That(_chat.FindMessages(CoralTab).Select(message => message.Text),
            Is.EqualTo(new[] { "hi", "still there?" }));
    }

    [Test]
    public void The_open_private_message_act_makes_an_empty_tab_and_selects_it()
    {
        _chat.OpenPrivateMessageTab("Coral");

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System, CoralTab }));
        Assert.That(_chat.SelectedTab, Is.EqualTo(CoralTab));
        Assert.That(_chat.FindMessages(CoralTab), Is.Empty);
    }

    [Test]
    public void The_open_private_message_act_only_selects_a_tab_that_exists()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage("Marlin", OwnName, "hello"));

        _chat.OpenPrivateMessageTab("Coral");

        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System, CoralTab, MarlinTab }));
        Assert.That(_chat.SelectedTab, Is.EqualTo(CoralTab));
    }

    [Test]
    public void A_private_message_tab_gets_the_marker_when_the_selected_tab_does_not_show_the_message()
    {
        _chat.Select(ChatTab.System);

        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.EqualTo(new[] { CoralTab }));
    }

    [Test]
    public void A_private_message_tab_gets_no_marker_while_all_is_selected()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));

        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.Empty);
    }

    [Test]
    public void A_close_removes_the_marker_so_that_the_tab_comes_back_with_no_old_marker()
    {
        _chat.Select(ChatTab.System);
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Close(CoralTab);

        _chat.OpenPrivateMessageTab("Coral");
        _chat.Select(ChatTab.System);

        Assert.That(_chat.IsUnread(CoralTab), Is.False);
    }

    [Test]
    public void The_ranked_private_message_tabs_have_unread_tabs_first_then_the_newest_activity_first()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage("Marlin", OwnName, "hello"));
        _chat.OpenPrivateMessageTab("Seawind");
        _chat.Select(ChatTab.System);
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "are you there?"));

        Assert.That(_chat.RankedPrivateMessageTabs,
            Is.EqualTo(new[] { CoralTab, new PrivateMessageChatTab("Seawind"), MarlinTab }));
    }

    [Test]
    public void An_unread_tab_with_older_activity_comes_before_a_read_tab_with_newer_activity()
    {
        _chat.Select(ChatTab.System);
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.OpenPrivateMessageTab("Marlin");

        Assert.That(_chat.RankedPrivateMessageTabs, Is.EqualTo(new[] { CoralTab, MarlinTab }));
    }

    [Test]
    public void A_close_removes_the_tab_from_the_ranked_private_message_tabs()
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage("Marlin", OwnName, "hello"));

        _chat.Close(MarlinTab);

        Assert.That(_chat.RankedPrivateMessageTabs, Is.EqualTo(new[] { CoralTab }));
    }

    [Test]
    public void A_private_message_tab_sends_to_its_player()
    {
        _chat.OpenPrivateMessageTab("Coral");

        Assert.That(_chat.Submit("hi", Level), Is.EqualTo(new OutgoingChatMessage(ToCoral, "hi")));
    }

    [TestCase("*hi")]
    [TestCase("!hi")]
    public void On_a_private_message_tab_a_channel_prefix_is_plain_text(string text)
    {
        _chat.ChangeParty(true);
        _chat.OpenPrivateMessageTab("Coral");

        Assert.That(_chat.Submit(text, Level), Is.EqualTo(new OutgoingChatMessage(ToCoral, text)));
    }

    [Test]
    public void An_at_name_prefix_sends_a_private_message_and_does_not_change_the_selected_tab()
    {
        var sent = _chat.Submit("@Coral hello  there", Level);

        Assert.That(sent, Is.EqualTo(new OutgoingChatMessage(ToCoral, "hello  there")));
        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.InputHistory, Is.EqualTo(new[] { "hello  there" }));
    }

    [Test]
    public void A_party_line_that_starts_with_an_at_name_goes_to_that_player()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);

        Assert.That(_chat.Submit("@Coral hi", Level), Is.EqualTo(new OutgoingChatMessage(ToCoral, "hi")));
    }

    [Test]
    public void An_at_name_prefix_on_a_private_message_tab_goes_to_the_named_player()
    {
        _chat.OpenPrivateMessageTab("Marlin");

        Assert.That(_chat.Submit("@Coral hi", Level), Is.EqualTo(new OutgoingChatMessage(ToCoral, "hi")));
    }

    [TestCase("@Coral")]
    [TestCase("@Coral   ")]
    public void An_at_name_with_no_text_selects_the_tab_of_that_player_when_it_exists(string text)
    {
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "hi"));
        _chat.Add(new PrivateChatMessage("Marlin", OwnName, "hello"));

        var attempt = _chat.Submit(text, Level);

        Assert.That(attempt, Is.EqualTo(new SelectedPrivateMessageTab(CoralTab)));
        Assert.That(_chat.SelectedTab, Is.EqualTo(CoralTab));
        Assert.That(_chat.InputHistory, Is.Empty);
    }

    [Test]
    public void An_at_name_with_no_text_makes_no_tab_when_the_tab_does_not_exist()
    {
        var attempt = _chat.Submit("@Coral", Level);

        Assert.That(attempt, Is.Null);
        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.SelectedTab, Is.EqualTo(ChatTab.All));
    }

    [Test]
    public void A_private_message_to_a_name_of_17_characters_sends_nothing()
    {
        Assert.That(_chat.Submit("@Abcdefghijklmnopq hi", Level), Is.Null);
        Assert.That(_chat.Submit("@Abcdefghijklmnopq", Level), Is.Null);
        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
    }

    [Test]
    public void A_private_message_to_a_name_of_16_characters_is_sent()
    {
        Assert.That(_chat.Submit("@Abcdefghijklmnop hi", Level),
            Is.EqualTo(new OutgoingChatMessage(new ChatTarget(ChatChannel.PrivateMessage, "Abcdefghijklmnop"), "hi")));
    }

    [TestCase("@ hi")]
    [TestCase("@")]
    public void An_at_with_no_name_is_plain_text(string text)
    {
        Assert.That(_chat.Submit(text, Level), Is.EqualTo(new OutgoingChatMessage(Local, text)));
    }

    [Test]
    public void An_at_name_prefix_shows_as_a_prefix_of_the_input()
    {
        Assert.That(_chat.ReadInput("@Coral hi"), Is.EqualTo(new ChatInput(ToCoral, "hi", true)));
    }

    [TestCase("hello", "@Coral hello")]
    [TestCase("*hello", "@Coral hello")]
    [TestCase("@Marlin hello", "@Coral hello")]
    [TestCase("@Marlin", "@Coral ")]
    [TestCase("", "@Coral ")]
    public void A_reply_puts_the_at_name_before_the_text_and_removes_a_prefix(string text, string replied)
    {
        Assert.That(_chat.WriteReply(text, "Coral"), Is.EqualTo(replied));
    }

    [Test]
    public void On_a_party_tab_a_reply_keeps_a_channel_character_that_is_plain_text()
    {
        _chat.ChangeParty(true);
        _chat.Select(ChatTab.Party);

        Assert.That(_chat.WriteReply("*hello", "Coral"), Is.EqualTo("@Coral *hello"));
    }

    [Test]
    public void The_reply_name_of_a_message_is_its_other_player_or_its_sender_and_never_the_own_name()
    {
        Assert.That(_chat.FindReplyName(new PrivateChatMessage(OwnName, "Coral", "hi")),
            Is.EqualTo("Coral"));
        Assert.That(_chat.FindReplyName(new ChannelChatMessage(ChatChannel.Local, "Coral", "hi")), Is.EqualTo("Coral"));
        Assert.That(_chat.FindReplyName(new ChannelChatMessage(ChatChannel.Local, OwnName, "hi")), Is.Null);
        Assert.That(_chat.FindReplyName(SystemMessage), Is.Null);
    }

    [TestCase(ChatChannel.Local)]
    [TestCase(ChatChannel.Party)]
    [TestCase(ChatChannel.Guild)]
    [TestCase(ChatChannel.World)]
    [TestCase(ChatChannel.Trade)]
    public void A_channel_message_of_a_blocked_sender_is_dropped(ChatChannel channel)
    {
        _chat.ChangeParty(true);
        _chat.ChangeGuild(true);
        _chat.Select(ChatTab.System);
        _blockList.Block("Coral");

        Assert.That(_chat.Add(new ChannelChatMessage(channel, "Coral", "hello")), Is.False);
        Assert.That(_chat.Add(new ChannelChatMessage(channel, "Marlin", "hello")), Is.True);

        Assert.That(_chat.Messages, Is.EqualTo(new[] { new ChannelChatMessage(channel, "Marlin", "hello") }));
    }

    [Test]
    public void A_private_message_of_a_blocked_sender_makes_no_message_no_tab_and_no_marker()
    {
        _blockList.Block("Coral");

        Assert.That(_chat.Add(new PrivateChatMessage("Coral", OwnName, "hi")), Is.False);

        Assert.That(_chat.Messages, Is.Empty);
        Assert.That(_chat.Tabs, Is.EqualTo(new[] { ChatTab.All, ChatTab.System }));
        Assert.That(_chat.Tabs.Where(_chat.IsUnread), Is.Empty);
    }

    [Test]
    public void The_own_private_message_to_a_blocked_player_shows_in_the_tab_of_that_player()
    {
        var message = new PrivateChatMessage(OwnName, "Coral", "stop");

        _blockList.Block("Coral");

        Assert.That(_chat.Add(message), Is.True);

        Assert.That(_chat.Tabs, Is.EqualTo(new ChatTab[] { ChatTab.All, ChatTab.System, CoralTab }));
        Assert.That(_chat.FindMessages(CoralTab), Is.EqualTo(new[] { message }));
    }

    [Test]
    public void The_own_message_shows_when_the_own_name_is_blocked()
    {
        var message = new ChannelChatMessage(ChatChannel.Local, OwnName, "hello");

        _blockList.Block(OwnName);

        Assert.That(_chat.Add(message), Is.True);
        Assert.That(_chat.Messages, Is.EqualTo(new[] { message }));
    }

    [Test]
    public void A_system_message_shows_when_it_holds_a_blocked_name()
    {
        _blockList.Block("Coral");

        Assert.That(_chat.Add(SystemMessage), Is.True);
        Assert.That(_chat.Messages, Is.EqualTo(new[] { SystemMessage }));
    }

    [Test]
    public void A_message_from_before_the_block_stays_and_a_message_from_during_the_block_does_not_come_back()
    {
        var before = new ChannelChatMessage(ChatChannel.World, "Coral", "before");
        var after = new ChannelChatMessage(ChatChannel.World, "Coral", "after");

        _chat.Add(before);
        _blockList.Block("Coral");
        _chat.Add(new ChannelChatMessage(ChatChannel.World, "Coral", "during"));
        _blockList.Unblock("Coral");
        _chat.Add(after);

        Assert.That(_chat.Messages, Is.EqualTo(new[] { before, after }));
    }

    [Test]
    public void A_private_message_tab_that_is_open_at_the_block_stays_with_its_old_messages()
    {
        var old = new PrivateChatMessage("Coral", OwnName, "hi");

        _chat.Add(old);
        _blockList.Block("Coral");
        _chat.Add(new PrivateChatMessage("Coral", OwnName, "are you there?"));

        Assert.That(_chat.Tabs, Is.EqualTo(new ChatTab[] { ChatTab.All, ChatTab.System, CoralTab }));
        Assert.That(_chat.FindMessages(CoralTab), Is.EqualTo(new[] { old }));
    }
}
