using System;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Guild;

[TestSuite]
[RequireGodotRuntime]
public class VaultLogViewTests
{
    private const string ViewPath = "res://Features/Guild/VaultLogView.tscn";

    private const uint PlayerId = 22;

    private const uint LongNameId = 40_000;

    private const int SwordItemId = 289;

    private const int UnknownItemId = 9_999;

    private const float ViewWidth = 497;

    private const float LongestPageHeight = 372;

    private static readonly DateTimeOffset EntryTime = new(2024, 12, 1, 21, 40, 0, TimeSpan.Zero);

    private static readonly ItemTable Items = new([new ItemEntry { Id = SwordItemId, Name = "Short Sword" }]);

    private VaultLog _log = null!;

    [BeforeTest]
    public void CreateLog()
    {
        var members = new GuildMemberList();

        members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", PlayerId),
        [
            new GuildMember(PlayerId, "Anne", "Champion", 40, true, GuildPermissions.ViewVault),
            new GuildMember(LongNameId, "CaptainBlackwood", "Voyager", 62, true, GuildPermissions.ViewVault),
        ], true));
        _log = new Vault(members, PlayerId, new ManualTimeProvider()).Log;
        _log.Open();
    }

    [TestCase]
    public void The_four_kinds_of_entries_show_the_action_and_the_item_or_the_gold()
    {
        ReceiveLog(new VaultLogEntry(EntryTime, 22, true, SwordItemId, 1),
            new VaultLogEntry(EntryTime, 40_000, false, SwordItemId, 40),
            new VaultLogEntry(EntryTime, 22, true, null, 150_000),
            new VaultLogEntry(EntryTime, 7, false, null, 2_000_000_000));

        var view = AddView();

        AssertThat(ShownRows(view)).ContainsExactly(
            new ShownRow("Anne", "Deposit", "1 Short Sword", false),
            new ShownRow("CaptainBlackwood", "Withdraw", "40 Short Sword", false),
            new ShownRow("Anne", "Deposit", "150,000", true),
            new ShownRow("Former member", "Withdraw", "2,000,000,000", true));
        AssertThat(view.EmptyLabel.Visible).IsFalse();
    }

    [TestCase]
    public void An_unknown_item_shows_its_id()
    {
        ReceiveLog(new VaultLogEntry(EntryTime, 22, true, UnknownItemId, 3));

        var view = AddView();

        AssertThat(ShownRows(view)).ContainsExactly(new ShownRow("Anne", "Deposit", "3 Item 9999", false));
    }

    [TestCase]
    public void The_empty_text_shows_only_after_the_answer()
    {
        var view = AddView();

        AssertThat(view.EmptyLabel.Visible).IsFalse();

        ReceiveLog();
        view.ShowLog(_log);

        AssertThat(view.EmptyLabel.Visible).IsTrue();
        AssertThat(ShownRows(view)).IsEmpty();
    }

    [TestCase]
    public async Task A_full_page_of_the_longest_texts_fits_in_the_window()
    {
        ReceiveLog(Enumerable.Repeat(new VaultLogEntry(EntryTime, 40_000, false, null, 2_000_000_000), 13)
            .ToArray());

        var view = AddView();

        await ISceneRunner.SyncProcessFrame;
        await ISceneRunner.SyncProcessFrame;

        var size = view.GetCombinedMinimumSize();

        AssertThat(ShownRows(view)).HasSize(13);
        AssertThat(size.X).IsLessEqual(ViewWidth);
        AssertThat(size.Y).IsLessEqual(LongestPageHeight);
    }

    private void ReceiveLog(params VaultLogEntry[] entries)
    {
        _log.Receive(new VaultLogReceivedEvent(entries.Length, entries));
    }

    private static ShownRow[] ShownRows(VaultLogView view)
    {
        return view.Rows.GetChildren().Cast<VaultLogRowView>().Where(row => row.Visible)
            .Select(row => new ShownRow(row.MemberLabel.Text, row.ActionLabel.Text,
                row.Gold.Visible ? row.GoldLabel.Text : row.ItemLabel.Text, row.Gold.Visible))
            .ToArray();
    }

    private VaultLogView AddView()
    {
        var view = GD.Load<PackedScene>(ViewPath).Instantiate<VaultLogView>();

        view.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(view);
        view.Setup(Items, new Localizer("en"));
        view.ShowLog(_log);

        return AutoFree(view)!;
    }

    private record ShownRow(string Member, string Action, string ItemOrGold, bool IsGold);
}
