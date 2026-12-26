using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenPKO.Client.Messages.Guild.Commands;
using OpenPKO.Client.Messages.Guild.Data;
using OpenPKO.Client.Messages.Guild.Events;

namespace OpenPKO.Client.Features.Guild;

public class VaultLog
{
    public const int PageLength = 13;

    private const string TimeFormat = "dd/MM HH:mm";

    private const string NameSeparator = " / ";

    private readonly GuildMemberList _members;

    private readonly uint _playerId;

    private readonly TimeProvider _timeProvider;

    private readonly List<VaultLogEntry> _entries = [];

    private bool _isOpened;

    private bool _isReceived;

    private bool _isPageRequested;

    private bool _isNextPageAwaited;

    public VaultLog(GuildMemberList members, uint playerId, TimeProvider timeProvider)
    {
        _members = members;
        _playerId = playerId;
        _timeProvider = timeProvider;
    }

    public int Page { get; private set; }

    public int PageCount { get; private set; }

    public bool IsEmpty => _isReceived && _entries.Count == 0;

    public bool CanGoToPreviousPage => Page > 1;

    public bool CanGoToNextPage => Page < PageCount && !_isNextPageAwaited;

    public IReadOnlyList<VaultLogRow> Rows =>
        _entries.Skip((Page - 1) * PageLength).Take(PageLength).Select(BuildRow).ToArray();

    public RequestVaultLogCommand Open()
    {
        Clear();
        _isOpened = true;

        return new RequestVaultLogCommand(_playerId);
    }

    public void Receive(VaultLogReceivedEvent received)
    {
        if (!_isOpened)
        {
            return;
        }

        _isReceived = true;
        _entries.Clear();
        Page = 1;
        PageCount = CountPages(received.EntryCount);
        AddPage(received.Entries);
    }

    public void ReceivePage(VaultLogPageReceivedEvent received)
    {
        if (!_isPageRequested)
        {
            return;
        }

        AddPage(received.Entries);

        if (_isNextPageAwaited && received.Entries.Count > 0)
        {
            Page++;
        }

        _isPageRequested = false;
        _isNextPageAwaited = false;
    }

    public void GoToPreviousPage()
    {
        if (!CanGoToPreviousPage)
        {
            return;
        }

        Page--;
        _isNextPageAwaited = false;
    }

    public RequestVaultLogPageCommand? GoToNextPage()
    {
        if (!CanGoToNextPage)
        {
            return null;
        }

        if (_entries.Count > Page * PageLength)
        {
            Page++;

            return null;
        }

        _isNextPageAwaited = true;

        if (_isPageRequested)
        {
            return null;
        }

        _isPageRequested = true;

        return new RequestVaultLogPageCommand(_playerId, _entries.Count);
    }

    public void Clear()
    {
        _entries.Clear();
        Page = 0;
        PageCount = 0;
        _isOpened = false;
        _isReceived = false;
        _isPageRequested = false;
        _isNextPageAwaited = false;
    }

    private void AddPage(IReadOnlyList<VaultLogEntry> entries)
    {
        _entries.AddRange(entries);

        if (entries.Count < PageLength)
        {
            PageCount = CountPages(_entries.Count);
        }
    }

    private VaultLogRow BuildRow(VaultLogEntry entry)
    {
        var time = TimeZoneInfo.ConvertTime(entry.Time, _timeProvider.LocalTimeZone)
            .ToString(TimeFormat, CultureInfo.InvariantCulture);

        return new VaultLogRow(time, FindMemberName(entry.ShortCharacterId), entry.IsDeposit, entry.ItemId,
            entry.Amount);
    }

    private string? FindMemberName(ushort shortCharacterId)
    {
        var names = _members.Members
            .Where(member => unchecked((ushort)member.CharacterId) == shortCharacterId)
            .Select(member => member.Name)
            .ToArray();

        return names.Length > 0 ? string.Join(NameSeparator, names) : null;
    }

    private static int CountPages(int entryCount)
    {
        return (entryCount + PageLength - 1) / PageLength;
    }
}
