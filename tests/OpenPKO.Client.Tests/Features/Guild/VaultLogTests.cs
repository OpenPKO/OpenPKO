using System;
using System.Linq;
using NUnit.Framework;
using OpenPKO.Client.Features.Guild;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;
using OpenPKO.Client.Tests.Tools.Debug.ServerPaths;

namespace OpenPKO.Client.Tests.Features.Guild;

public class VaultLogTests
{
    private const uint PlayerId = 12;

    private const int AppleId = 3_000;

    private static readonly DateTimeOffset NewestTime = new(2024, 12, 1, 21, 40, 0, TimeSpan.Zero);

    private GuildMemberList _members;

    private Vault _vault;

    private VaultLog _log;

    [SetUp]
    public void CreateLog()
    {
        _members = new GuildMemberList();
        _vault = new Vault(_members, PlayerId, new FakeTimeProvider());
        _log = _vault.Log;
        FillGuild(BuildMember(PlayerId, "Anne"));
    }

    [Test]
    public void The_first_answer_gives_page_1_and_the_number_of_pages()
    {
        var request = _log.Open();

        Assert.That(request, Is.EqualTo(new RequestVaultLogCommand(PlayerId)));
        Assert.That(_log.PageCount, Is.Zero);
        Assert.That(_log.IsEmpty, Is.False);

        ReceiveLog(29, 13);

        Assert.That(_log.Page, Is.EqualTo(1));
        Assert.That(_log.PageCount, Is.EqualTo(3));
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(1, 13)));
        Assert.That(_log.CanGoToPreviousPage, Is.False);
        Assert.That(_log.CanGoToNextPage, Is.True);
    }

    [TestCase(1, 1)]
    [TestCase(13, 1)]
    [TestCase(14, 2)]
    [TestCase(26, 2)]
    [TestCase(27, 3)]
    public void The_last_page_can_be_full_or_short(int entryCount, int pageCount)
    {
        _log.Open();
        ReceiveLog(entryCount, Math.Min(entryCount, 13));

        for (var page = 2; page <= pageCount; page++)
        {
            _log.GoToNextPage();
            ReceivePage((page - 1) * 13, Math.Min(entryCount - (page - 1) * 13, 13));
        }

        Assert.That(_log.Page, Is.EqualTo(pageCount));
        Assert.That(_log.PageCount, Is.EqualTo(pageCount));
        Assert.That(ShownAmounts().Last(), Is.EqualTo(entryCount));
        Assert.That(_log.CanGoToNextPage, Is.False);
        Assert.That(_log.GoToNextPage(), Is.Null);
    }

    [Test]
    public void An_empty_log_has_no_pages()
    {
        _log.Open();
        ReceiveLog(0, 0);

        Assert.That(_log.IsEmpty, Is.True);
        Assert.That(_log.PageCount, Is.Zero);
        Assert.That(_log.Rows, Is.Empty);
        Assert.That(_log.CanGoToPreviousPage, Is.False);
        Assert.That(_log.CanGoToNextPage, Is.False);
    }

    [Test]
    public void The_next_page_is_asked_for_once_and_the_page_number_changes_with_the_answer()
    {
        _log.Open();
        ReceiveLog(29, 13);

        Assert.That(_log.GoToNextPage(), Is.EqualTo(new RequestVaultLogPageCommand(PlayerId, 13)));
        Assert.That(_log.CanGoToNextPage, Is.False);
        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(_log.Page, Is.EqualTo(1));

        ReceivePage(13, 13);

        Assert.That(_log.Page, Is.EqualTo(2));
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(14, 13)));
        Assert.That(_log.GoToNextPage(), Is.EqualTo(new RequestVaultLogPageCommand(PlayerId, 26)));
    }

    [Test]
    public void A_page_that_the_client_has_sends_no_request()
    {
        ShowLastOfThreePages();

        _log.GoToPreviousPage();

        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(14, 13)));

        _log.GoToPreviousPage();
        _log.GoToPreviousPage();

        Assert.That(_log.Page, Is.EqualTo(1));
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(1, 13)));
        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(_log.Page, Is.EqualTo(3));
        Assert.That(ShownAmounts(), Is.EqualTo(new[] { 27, 28, 29 }));
    }

    [Test]
    public void Previous_during_the_wait_for_a_page_keeps_the_earlier_page_and_the_answer_is_kept()
    {
        _log.Open();
        ReceiveLog(39, 13);
        _log.GoToNextPage();
        ReceivePage(13, 13);
        _log.GoToNextPage();

        _log.GoToPreviousPage();

        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(_log.GoToNextPage(), Is.Null);

        _log.GoToPreviousPage();
        ReceivePage(26, 13);

        Assert.That(_log.Page, Is.EqualTo(1));
        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(_log.GoToNextPage(), Is.Null);
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(27, 13)));
    }

    [Test]
    public void An_empty_page_answer_keeps_the_page_and_makes_it_the_last_one()
    {
        _log.Open();
        ReceiveLog(29, 13);
        _log.GoToNextPage();
        ReceivePage(13, 0);

        Assert.That(_log.Page, Is.EqualTo(1));
        Assert.That(_log.PageCount, Is.EqualTo(1));
        Assert.That(_log.CanGoToNextPage, Is.False);
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(1, 13)));
    }

    [Test]
    public void A_page_answer_that_ends_early_is_the_last_page()
    {
        _log.Open();
        ReceiveLog(39, 13);
        _log.GoToNextPage();
        ReceivePage(13, 2);

        Assert.That(_log.Page, Is.EqualTo(2));
        Assert.That(_log.PageCount, Is.EqualTo(2));
        Assert.That(_log.CanGoToNextPage, Is.False);
        Assert.That(ShownAmounts(), Is.EqualTo(new[] { 14, 15 }));
    }

    [Test]
    public void The_opening_removes_the_entries_and_a_page_answer_of_the_earlier_opening_is_ignored()
    {
        _log.Open();
        ReceiveLog(29, 13);
        _log.GoToNextPage();
        _log.Open();

        Assert.That(_log.Rows, Is.Empty);
        Assert.That(_log.PageCount, Is.Zero);

        ReceivePage(13, 13);

        Assert.That(_log.Rows, Is.Empty);

        ReceiveLog(30, 13);

        Assert.That(_log.Page, Is.EqualTo(1));
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(1, 13)));
        Assert.That(_log.GoToNextPage(), Is.EqualTo(new RequestVaultLogPageCommand(PlayerId, 13)));
    }

    [Test]
    public void Two_answers_to_two_openings_do_not_mix_with_the_next_page()
    {
        _log.Open();
        _log.Open();
        ReceiveLog(29, 13);
        _log.GoToNextPage();
        ReceiveLog(30, 13);

        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(1, 13)));

        ReceivePage(13, 13);

        Assert.That(_log.Page, Is.EqualTo(2));
        Assert.That(ShownAmounts(), Is.EqualTo(Enumerable.Range(14, 13)));
    }

    [Test]
    public void A_clear_of_the_vault_removes_the_log_and_a_late_answer_is_ignored()
    {
        _log.Open();
        ReceiveLog(29, 13);
        _log.GoToNextPage();

        _vault.Clear();

        Assert.That(_log.Rows, Is.Empty);
        Assert.That(_log.PageCount, Is.Zero);

        ReceiveLog(29, 13);
        ReceivePage(13, 13);

        Assert.That(_log.Rows, Is.Empty);
        Assert.That(_log.IsEmpty, Is.False);
    }

    [Test]
    public void The_member_is_the_one_whose_id_has_the_same_last_16_bits()
    {
        FillGuild(BuildMember(PlayerId, "Anne"), BuildMember(40_000, "Ayla"), BuildMember(200_000, "Marcus"));
        ShowEntries(BuildEntry(12), BuildEntry(40_000), BuildEntry(3_392), BuildEntry(7));

        Assert.That(ShownNames(), Is.EqualTo(new[] { "Anne", "Ayla", "Marcus", null }));
    }

    [Test]
    public void With_two_members_for_one_id_the_row_names_both()
    {
        FillGuild(BuildMember(PlayerId, "Anne"), BuildMember(PlayerId + 65_536, "Marcus"));
        ShowEntries(BuildEntry((ushort)PlayerId));

        Assert.That(ShownNames(), Is.EqualTo(new[] { "Anne / Marcus" }));
    }

    [Test]
    public void The_names_follow_the_member_list()
    {
        FillGuild(BuildMember(PlayerId, "Anne"), BuildMember(40_000, "Ayla"));
        ShowEntries(BuildEntry(40_000));

        _members.Remove(40_000);

        Assert.That(ShownNames(), Is.EqualTo(new string[] { null }));

        _members.Add(BuildMember(40_000, "Ayla"));

        Assert.That(ShownNames(), Is.EqualTo(new[] { "Ayla" }));
    }

    [Test]
    public void The_time_shows_in_the_local_time_zone()
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test", new TimeSpan(5, 30, 0), "Test", "Test");
        _log = new Vault(_members, PlayerId, new FakeTimeProvider(zone)).Log;
        ShowEntries(BuildEntry(12));

        Assert.That(_log.Rows.Single().Time, Is.EqualTo("02/12 03:10"));
    }

    [Test]
    public void A_row_keeps_the_action_and_the_item_or_the_gold()
    {
        ShowEntries(new VaultLogEntry(NewestTime, 12, true, AppleId, 40),
            new VaultLogEntry(NewestTime, 12, false, null, 2_000_000_000));

        Assert.That(_log.Rows, Is.EqualTo(new[]
        {
            new VaultLogRow("01/12 21:40", "Anne", true, AppleId, 40),
            new VaultLogRow("01/12 21:40", "Anne", false, null, 2_000_000_000),
        }));
    }

    private void ShowLastOfThreePages()
    {
        _log.Open();
        ReceiveLog(29, 13);
        _log.GoToNextPage();
        ReceivePage(13, 13);
        _log.GoToNextPage();
        ReceivePage(26, 3);
    }

    private void ShowEntries(params VaultLogEntry[] entries)
    {
        _log.Open();
        _log.Receive(new VaultLogReceivedEvent(entries.Length, entries));
    }

    private void ReceiveLog(int entryCount, int pageEntryCount)
    {
        _log.Receive(new VaultLogReceivedEvent(entryCount, BuildEntries(0, pageEntryCount)));
    }

    private void ReceivePage(int earlierEntryCount, int pageEntryCount)
    {
        _log.ReceivePage(new VaultLogPageReceivedEvent(BuildEntries(earlierEntryCount, pageEntryCount)));
    }

    private long[] ShownAmounts()
    {
        return _log.Rows.Select(row => row.Amount).ToArray();
    }

    private string[] ShownNames()
    {
        return _log.Rows.Select(row => row.MemberName).ToArray();
    }

    private void FillGuild(params GuildMember[] members)
    {
        _members.ReceivePage(new GuildMemberPageReceivedEvent(0, new GuildHeader(5, "Crew", 4), members, true));
    }

    private static GuildMember BuildMember(uint characterId, string name)
    {
        return new GuildMember(characterId, name, "Champion", 40, true, GuildPermissions.ViewVault);
    }

    private static VaultLogEntry[] BuildEntries(int earlierEntryCount, int count)
    {
        return Enumerable.Range(earlierEntryCount + 1, count)
            .Select(number => new VaultLogEntry(NewestTime, 12, true, null, number)).ToArray();
    }

    private static VaultLogEntry BuildEntry(ushort shortCharacterId)
    {
        return new VaultLogEntry(NewestTime, shortCharacterId, true, null, 1);
    }
}
