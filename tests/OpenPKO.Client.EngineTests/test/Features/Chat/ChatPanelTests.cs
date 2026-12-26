using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Blocking;
using OpenPKO.Client.Features.Chat;
using OpenPKO.Client.Messages.Chat;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Chat;

[TestSuite]
[RequireGodotRuntime]
public class ChatPanelTests
{
    private const string PanelPath = "res://Features/Chat/ChatPanel.tscn";

    private const int SettleFrames = 4;

    private const double FadeWaitSeconds = 0.5;

    private const int EmoticonCount = 21;

    private const float PickerRowGap = 4;

    private const float PickerRowRightInset = 6;

    private static readonly StringName CancelAction = "ui_cancel";

    private static readonly StringName InputFontName = "font";

    private static readonly StringName InputFontSizeName = "font_size";

    private string _settingsPath = null!;

    [BeforeTest]
    public void CreateSettingsPath()
    {
        _settingsPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    }

    [AfterTest]
    public void RemoveSettingsFile()
    {
        if (File.Exists(_settingsPath))
        {
            File.Delete(_settingsPath);
        }
    }

    [TestCase]
    public void With_no_saved_size_the_panel_is_520_by_300()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        AssertThat(panel.Size).IsEqual(new Vector2(520, 300));
    }

    [TestCase]
    public void The_saved_size_comes_back_after_a_restart()
    {
        new ClientSettings(_settingsPath).ChangeChatPanelSize(new Vector2I(400, 240));

        var panel = AddPanel(new ClientSettings(_settingsPath));

        AssertThat(panel.Size).IsEqual(new Vector2(400, 240));
    }

    [TestCase]
    public void A_saved_size_outside_the_range_moves_into_the_range()
    {
        new ClientSettings(_settingsPath).ChangeChatPanelSize(new Vector2I(2000, 50));

        var panel = AddPanel(new ClientSettings(_settingsPath));

        AssertThat(panel.Size).IsEqual(new Vector2(618, 160));
    }

    [TestCase]
    public async Task While_idle_the_frame_the_tab_row_and_the_scroll_bar_hide_and_the_input_row_keeps_its_background()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        await Settle();

        AssertThat(panel.Frame.SelfModulate.A).IsEqual(0f);
        AssertThat(panel.Body.SelfModulate.A).IsEqual(0f);
        AssertThat(panel.TabRow.Modulate.A).IsEqual(0f);
        AssertThat(panel.MessageScroll.GetVScrollBar().Modulate.A).IsEqual(0f);
        AssertThat(panel.TopEdge.IsVisibleInTree()).IsFalse();
        AssertThat(panel.InputRow.IsVisibleInTree()).IsTrue();
        AssertThat(panel.InputRow.SelfModulate.A).IsEqual(1f);
    }

    [TestCase]
    public async Task Focus_in_the_input_shows_the_frame_the_tab_row_and_the_scroll_bar()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        await Settle();
        panel.InputEdit.GrabFocus();
        await WaitSeconds(panel, FadeWaitSeconds);

        AssertActive(panel);
    }

    [TestCase]
    public async Task The_pointer_on_the_lines_of_an_idle_panel_shows_the_frame_the_tab_row_and_the_scroll_bar()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));
        var linePoint = panel.MessageScroll.GetGlobalRect().GetCenter();

        await Settle();
        panel.GetViewport().PushInput(new InputEventMouseMotion
        {
            Position = linePoint, GlobalPosition = linePoint, Relative = Vector2.One
        }, true);
        await WaitSeconds(panel, FadeWaitSeconds);

        AssertActive(panel);
    }

    [TestCase]
    public async Task The_pointer_on_the_lines_is_on_the_world_and_the_pointer_on_the_input_is_not()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));
        var viewport = panel.GetViewport();

        await Settle();
        await MovePointer(panel, panel.MessageScroll.GetGlobalRect().GetCenter());

        AssertThat(viewport.FindHoveredBlockingControl()).IsNull();

        await MovePointer(panel, panel.InputEdit.GetGlobalRect().GetCenter());

        AssertThat(viewport.FindHoveredBlockingControl()).IsEqual(panel.InputEdit);
    }

    [TestCase]
    public async Task The_tab_list_holds_the_private_message_tabs_that_do_not_fit_and_shows_the_dot_of_an_unread_tab()
    {
        var chat = CreateChat();
        var panel = AddPanel(new ClientSettings(_settingsPath), chat);

        for (var number = 1; number <= 12; number++)
        {
            chat.Add(new PrivateChatMessage($"Deckhand{number:00}", "Xena", "hi"));
        }

        chat.Select(ChatTab.System);
        chat.Add(new PrivateChatMessage("Deckhand12", "Xena", "are you there?"));
        await Settle();
        panel.TabListButton.EmitSignal(BaseButton.SignalName.Pressed);

        var rowTabs = panel.Tabs.GetChildren().OfType<Button>()
            .Where(button => button.Visible && button != panel.TabListButton).ToList();
        var listedNames = panel.TabListItems.GetChildren().Select(row => row.GetChild<Button>(0).Text).ToList();

        AssertThat(panel.TabListButton.Visible).IsTrue();
        AssertThat(panel.TabListButton.Text).IsEqual($"+{listedNames.Count}");
        AssertThat(panel.TabListButton.Icon).IsNotNull();
        AssertThat(rowTabs.Count + listedNames.Count).IsEqual(14);
        AssertThat(rowTabs.Last().GetGlobalRect().End.X <= panel.TabListButton.GetGlobalRect().Position.X).IsTrue();
        AssertThat(listedNames[0]).IsEqual("Deckhand12");
        AssertThat(panel.TabListMenu.GetGlobalRect().End.Y <= panel.InputRow.GetGlobalRect().Position.Y).IsTrue();
    }

    [TestCase]
    public void A_click_on_the_sender_name_of_a_line_puts_the_at_name_before_the_input_text_and_focuses_the_input()
    {
        var chat = CreateChat();
        var panel = AddPanel(new ClientSettings(_settingsPath), chat);

        chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", "hi"));
        panel.InputEdit.Text = "*see you";

        panel.Messages.GetChild<ChatMessageLabel>(0).EmitSignal(RichTextLabel.SignalName.MetaClicked, "Coral");

        AssertThat(panel.InputEdit.Text).IsEqual("@Coral see you");
        AssertThat(panel.InputEdit.HasFocus()).IsTrue();
    }

    [TestCase]
    public void When_the_party_ends_while_the_send_channel_list_is_open_the_list_closes()
    {
        var chat = CreateChat();
        var panel = AddPanel(new ClientSettings(_settingsPath), chat);

        chat.ChangeParty(true);
        panel.SendChannelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(panel.SendChannelMenu.Visible).IsTrue();

        chat.ChangeParty(false);

        AssertThat(panel.SendChannelMenu.Visible).IsFalse();
    }

    [TestCase]
    public void A_refresh_with_the_same_send_channels_keeps_the_send_channel_list_open()
    {
        var chat = CreateChat();
        var panel = AddPanel(new ClientSettings(_settingsPath), chat);

        panel.SendChannelButton.EmitSignal(BaseButton.SignalName.Pressed);
        chat.Add(new SystemChatMessage("Obtained Apple x 1"));

        AssertThat(panel.SendChannelMenu.Visible).IsTrue();
    }

    private static void AssertActive(ChatPanel panel)
    {
        AssertThat(panel.Frame.SelfModulate.A).IsEqual(1f);
        AssertThat(panel.Body.SelfModulate.A).IsEqual(1f);
        AssertThat(panel.TabRow.Modulate.A).IsEqual(1f);
        AssertThat(panel.MessageScroll.GetVScrollBar().Modulate.A).IsEqual(1f);
        AssertThat(panel.TopEdge.IsVisibleInTree()).IsTrue();
    }

    [TestCase]
    public async Task An_emoticon_code_in_a_line_shows_as_a_picture_and_a_code_with_no_picture_stays_text()
    {
        var chat = CreateChat();
        var panel = AddPanel(new ClientSettings(_settingsPath), chat,
            await EmoticonSet.Load(TestContent.ServerContent.TextureCache));

        chat.Add(new ChannelChatMessage(ChatChannel.Local, "Coral", "hello #05 #21"));
        chat.Add(new SystemChatMessage("#20[b]"));

        var lines = panel.Messages.GetChildren().OfType<RichTextLabel>().Select(line => line.GetParsedText()).ToArray();

        AssertThat(lines).ContainsExactly("[Local] Coral: hello   #21", "[System]  [b]");
    }

    [TestCase]
    public async Task The_emoticon_button_opens_the_grid_above_the_input_row_and_a_second_press_closes_it()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());

        await Settle();
        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);

        var gridRect = panel.EmoticonPicker.GetGlobalRect();
        var rowRect = panel.InputRow.GetGlobalRect();

        AssertThat(panel.EmoticonPicker.Visible).IsTrue();
        AssertThat(gridRect.End.Y).IsEqual(rowRect.Position.Y - PickerRowGap);
        AssertThat(gridRect.End.X).IsEqual(rowRect.End.X - PickerRowRightInset);

        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(panel.EmoticonPicker.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_grid_shows_the_21_converted_pictures_in_code_order()
    {
        var emoticons = await EmoticonSet.Load(TestContent.ServerContent.TextureCache);
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: emoticons);

        var pictures = panel.EmoticonPicker.Cells.GetChildren().Cast<EmoticonCell>().Select(cell => cell.Picture)
            .ToArray();

        AssertThat(pictures.Length).IsEqual(EmoticonCount);
        AssertThat(pictures).ContainsExactly(emoticons.Emoticons.Select(emoticon => emoticon.Picture).ToArray());
        AssertThat(pictures.All(picture => picture != null)).IsTrue();
    }

    [TestCase]
    public void A_press_on_a_picture_plays_no_click()
    {
        var audio = TestAudioSystem.Create();

        try
        {
            var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());

            panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);
            PressEmoticonCell(panel, 5);

            AssertThat(audio.PlayingSounds).ContainsExactly(AudioSystem.ClickSound);
        }
        finally
        {
            audio.Free();
        }
    }

    [TestCase]
    public void A_press_on_picture_6_closes_the_grid_focuses_the_input_and_puts_05_at_the_caret()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());

        panel.InputEdit.Text = "hi there";
        panel.InputEdit.CaretColumn = 3;
        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);
        PressEmoticonCell(panel, 5);

        AssertThat(panel.EmoticonPicker.Visible).IsFalse();
        AssertThat(panel.InputEdit.HasFocus()).IsTrue();
        AssertThat(panel.InputEdit.Text).IsEqual("hi \uE005there");
        AssertThat(panel.InputEdit.CaretColumn).IsEqual(4);
    }

    [TestCase]
    public void With_fewer_than_3_characters_of_space_left_a_press_on_a_picture_puts_nothing_into_the_input()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());
        var text = new string('a', ChatLog.LongestTextLength - 2);

        panel.InputEdit.Text = text;
        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);
        PressEmoticonCell(panel, 5);

        AssertThat(panel.EmoticonPicker.Visible).IsFalse();
        AssertThat(panel.InputEdit.Text).IsEqual(text);
    }

    [TestCase]
    public void Esc_closes_the_grid()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());

        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);
        panel.GetViewport().PushInput(new InputEventAction { Action = CancelAction, Pressed = true });

        AssertThat(panel.EmoticonPicker.Visible).IsFalse();
    }

    [TestCase]
    public void The_grid_and_the_send_channel_list_close_each_other()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath), emoticons: CreateEmoticons());

        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);
        panel.SendChannelButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(panel.SendChannelMenu.Visible).IsTrue();
        AssertThat(panel.EmoticonPicker.Visible).IsFalse();

        panel.EmoticonButton.EmitSignal(BaseButton.SignalName.Pressed);

        AssertThat(panel.EmoticonPicker.Visible).IsTrue();
        AssertThat(panel.SendChannelMenu.Visible).IsFalse();
    }

    [TestCase]
    public async Task Typed_05_shows_as_one_picture_and_the_caret_is_after_it()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        FocusInput(panel);
        TypeText(panel, "hi #05");
        await ISceneRunner.SyncProcessFrame;

        AssertThat(panel.InputEdit.Text).IsEqual("hi \uE005");
        AssertThat(panel.InputEdit.CaretColumn).IsEqual(4);
    }

    [TestCase]
    public async Task A_code_with_no_picture_stays_text_in_the_input()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        FocusInput(panel);
        TypeText(panel, "#21 #5 #");
        await ISceneRunner.SyncProcessFrame;

        AssertThat(panel.InputEdit.Text).IsEqual("#21 #5 #");
    }

    [TestCase]
    public async Task Backspace_after_a_picture_removes_the_full_picture()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        FocusInput(panel);
        TypeText(panel, "a#05");
        await ISceneRunner.SyncProcessFrame;
        PressKey(panel, Key.Backspace);
        await ISceneRunner.SyncProcessFrame;

        AssertThat(panel.InputEdit.Text).IsEqual("a");
    }

    [TestCase]
    public async Task Undo_after_a_typed_picture_brings_back_the_text_before_the_last_letter()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        FocusInput(panel);
        TypeText(panel, "a#0");
        await ISceneRunner.SyncProcessFrame;
        TypeText(panel, "5");
        await ISceneRunner.SyncProcessFrame;
        panel.InputEdit.MenuOption((int)LineEdit.MenuItems.Undo);

        AssertThat(panel.InputEdit.Text).IsEqual("a#0");
    }

    [TestCase]
    public async Task Undo_after_a_picture_from_the_grid_removes_only_the_picture()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));

        FocusInput(panel);
        TypeText(panel, "1");
        await ISceneRunner.SyncProcessFrame;
        TypeText(panel, "2");
        await ISceneRunner.SyncProcessFrame;
        PressEmoticonCell(panel, 1);
        await ISceneRunner.SyncProcessFrame;
        panel.InputEdit.MenuOption((int)LineEdit.MenuItems.Undo);

        AssertThat(panel.InputEdit.Text).IsEqual("12");
    }

    [TestCase]
    public async Task A_send_of_an_input_with_a_picture_sends_the_code_and_up_brings_the_picture_back()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));
        var sent = new List<string>();

        panel.SendRequested += (_, text) => sent.Add(text);
        FocusInput(panel);
        TypeText(panel, "hi #05");
        await ISceneRunner.SyncProcessFrame;
        PressKey(panel, Key.Enter);

        AssertThat(sent).ContainsExactly("hi #05");

        FocusInput(panel);
        PressKey(panel, Key.Up);

        AssertThat(panel.InputEdit.Text).IsEqual("hi \uE005");
    }

    [TestCase]
    public async Task An_input_with_33_pictures_takes_1_more_letter_and_no_more()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));
        var pictures = new string('\uE005', 33);

        FocusInput(panel);
        TypeText(panel, string.Concat(Enumerable.Repeat("#05", 33)));
        await ISceneRunner.SyncProcessFrame;
        TypeText(panel, "a");
        await ISceneRunner.SyncProcessFrame;
        TypeText(panel, "b");
        await ISceneRunner.SyncProcessFrame;

        AssertThat(panel.InputEdit.Text).IsEqual(pictures + "a");
        AssertThat(panel.InputEdit.CaretColumn).IsEqual(34);
    }

    [TestCase]
    public async Task A_letter_after_a_full_message_from_the_input_history_does_not_go_in()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath));
        var message = string.Concat(Enumerable.Repeat("#05", 33)) + "a";

        FocusInput(panel);
        TypeText(panel, message);
        await ISceneRunner.SyncProcessFrame;
        PressKey(panel, Key.Enter);
        FocusInput(panel);
        PressKey(panel, Key.Up);
        TypeText(panel, "b");
        await ISceneRunner.SyncProcessFrame;

        AssertThat(panel.InputEdit.Text).IsEqual(new string('', 33) + "a");
    }

    [TestCase]
    public async Task The_input_font_draws_a_picture_18_px_wide_and_a_picture_does_not_move_the_text_line()
    {
        var panel = AddPanel(new ClientSettings(_settingsPath),
            emoticons: await EmoticonSet.Load(TestContent.ServerContent.TextureCache));
        var font = panel.InputEdit.GetThemeFont(InputFontName);
        var fontSize = panel.InputEdit.GetThemeFontSize(InputFontSizeName);
        var text = new TextLine();
        var textWithPicture = new TextLine();

        text.AddString("hi", font, fontSize);
        textWithPicture.AddString("hi \uE005", font, fontSize);

        AssertThat(font.HasChar(0xE005)).IsTrue();
        AssertThat(font.GetCharSize(0xE005, fontSize).X).IsEqual((float)ChatTextLabel.PictureSize);
        AssertThat(textWithPicture.GetLineAscent()).IsEqual(text.GetLineAscent());
        AssertThat(textWithPicture.GetLineDescent()).IsEqual(text.GetLineDescent());
    }

    private static void FocusInput(ChatPanel panel)
    {
        panel.InputEdit.GrabFocus();
        panel.InputEdit.Edit();
    }

    private static void TypeText(ChatPanel panel, string text)
    {
        foreach (var character in text)
        {
            panel.GetViewport().PushInput(new InputEventKey { Unicode = character, Pressed = true });
        }
    }

    private static void PressKey(ChatPanel panel, Key key)
    {
        panel.GetViewport().PushInput(new InputEventKey { Keycode = key, Pressed = true });
    }

    private static EmoticonSet CreateEmoticons()
    {
        return new EmoticonSet(Enumerable.Range(0, EmoticonCount).Select(index => new Emoticon(index, null)).ToArray());
    }

    private static void PressEmoticonCell(ChatPanel panel, int index)
    {
        panel.EmoticonPicker.Cells.GetChild<EmoticonCell>(index).EmitSignal(BaseButton.SignalName.Pressed);
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < SettleFrames; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static async Task MovePointer(Control control, Vector2 point)
    {
        control.GetViewport().PushInput(new InputEventMouseMotion
        {
            Position = point, GlobalPosition = point, Relative = Vector2.One
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task WaitSeconds(Node node, double seconds)
    {
        var tree = node.GetTree();

        await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        await ISceneRunner.SyncProcessFrame;
    }

    private static ChatLog CreateChat()
    {
        return new ChatLog("Xena",
            new BlockList(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName(), BlockList.FileName)));
    }

    private static ChatPanel AddPanel(ClientSettings settings, ChatLog? chat = null, EmoticonSet? emoticons = null)
    {
        var panel = GD.Load<PackedScene>(PanelPath).Instantiate<ChatPanel>();

        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(panel);
        var localizer = new Localizer("en");
        var panelChat = chat ?? CreateChat();

        panel.Setup(localizer, panelChat, new SystemFeed(panelChat, localizer), settings,
            emoticons ?? CreateEmoticons());

        return AutoFree(panel)!;
    }
}
