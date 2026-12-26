using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using OpenPKO.Client.Features.Characters;
using OpenPKO.Client.Messages.NpcDialog.Commands;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.NpcDialog.Events;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Features.NpcDialogs;

public partial class NpcDialog
{
    private const float DialogRange = 3f;

    private const char NamePrefixEnd = ':';

    private const int MaximumOptionCount = 8;

    private const char LinkOptionStart = '@';

    private const string LinkAddressStart = "http";

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(3);

    private byte _pageId;

    private TimeSpan _waitTime;

    private IReadOnlyList<byte> _questPageIndexes = [];

    private int? _focusedRowIndex;

    private int? _selectedQuestIndex;

    private bool _isQuestActionSent;

    private string _npcFullName = string.Empty;

    public bool IsOpen { get; private set; }

    public uint NpcId { get; private set; }

    public string NpcName { get; private set; } = string.Empty;

    public string NpcRole { get; private set; } = string.Empty;

    public string Text { get; private set; } = string.Empty;

    public IReadOnlyList<MarkupPart> TextParts { get; private set; } = [];

    public IReadOnlyList<NpcDialogQuest> Quests { get; private set; } = [];

    public IReadOnlyList<NpcDialogOption> Options { get; private set; } = [];

    public NpcDialogQuestPage? QuestPage { get; private set; }

    public int? SelectedRewardIndex { get; private set; }

    public bool IsWaiting { get; private set; }

    public int? FocusedQuestIndex => QuestPage == null && _focusedRowIndex < Quests.Count ? _focusedRowIndex : null;

    public int? FocusedOptionIndex => QuestPage == null && _focusedRowIndex >= Quests.Count
        ? _focusedRowIndex - Quests.Count
        : null;

    public bool CanSelectRewards => QuestPage is
        { State: NpcDialogQuestState.Ready, Details: { RewardMode: QuestRewardMode.SelectOne, Rewards.Count: > 0 } };

    public bool CanAccept => QuestPage is { State: NpcDialogQuestState.New } && !IsWaiting;

    public bool CanComplete => QuestPage is { State: NpcDialogQuestState.Ready } && !IsWaiting
                                                                             && (!CanSelectRewards
                                                                                 || SelectedRewardIndex != null);

    public static IReadOnlyList<MarkupPart> ParseServerText(string text)
    {
        return MarkupParser.Parse(JoinLegacyLines(text));
    }

    public static bool IsInRange(Vector2 playerPosition, Vector2 npcPosition)
    {
        return Vector2.Distance(playerPosition, npcPosition) <= DialogRange;
    }

    public void SetPage(NpcDialogPageShownEvent shown, string npcFullName)
    {
        var name = NpcFullName.Parse(npcFullName);

        NpcRole = name.Role;
        NpcName = name.Name;
        NpcId = shown.NpcId;
        _npcFullName = npcFullName;
        Text = CleanText(shown.Text);
        TextParts = MarkupParser.Parse(Text);
        var quests = shown.Quests.Select((quest, index) => new PageQuest(quest, (byte)index))
            .OrderBy(pageQuest => QuestOrder(pageQuest.Quest.State))
            .ToList();

        Quests = quests.Select(pageQuest => pageQuest.Quest).ToList();
        Options = shown.Options.Take(MaximumOptionCount).Select(ParseOption).ToList();
        QuestPage = null;
        SelectedRewardIndex = null;
        IsWaiting = false;
        IsOpen = true;
        _questPageIndexes = quests.Select(pageQuest => pageQuest.PageIndex).ToList();
        _focusedRowIndex = null;
        _selectedQuestIndex = null;
        _isQuestActionSent = false;
        _pageId = shown.PageId;
    }

    public NpcDialogStep SelectQuest(int index)
    {
        if (!IsOpen || IsWaiting || QuestPage != null || index < 0 || index >= Quests.Count)
        {
            return NpcDialogStep.None;
        }

        _focusedRowIndex = index;
        _selectedQuestIndex = index;
        StartWaiting();

        return new NpcDialogStep(new SelectNpcDialogQuestCommand(NpcId, _questPageIndexes[index]),
            IsDialogChanged: true);
    }

    public bool SetQuestPage(QuestPageShownEvent shown)
    {
        if (!IsOpen || shown.NpcId != NpcId)
        {
            return false;
        }

        QuestPage = new NpcDialogQuestPage(shown.Title, shown.State, shown.Details,
            MarkupParser.Parse(CleanText(shown.Details.Text)));
        SelectedRewardIndex = null;
        IsWaiting = false;
        _isQuestActionSent = false;

        return true;
    }

    public bool SelectReward(int index)
    {
        if (!CanSelectRewards || IsWaiting || index < 0 || index >= QuestPage!.Details.Rewards.Count)
        {
            return false;
        }

        SelectedRewardIndex = index;

        return true;
    }

    public NpcDialogStep AcceptQuest()
    {
        if (!CanAccept)
        {
            return NpcDialogStep.None;
        }

        StartQuestAction();

        return new NpcDialogStep(new AcceptQuestCommand(NpcId), new OpenNpcDialogCommand(NpcId),
            IsDialogChanged: true);
    }

    public NpcDialogStep CompleteQuest()
    {
        if (!CanComplete)
        {
            return NpcDialogStep.None;
        }

        StartQuestAction();

        return new NpcDialogStep(new CompleteQuestCommand(NpcId, (byte)(SelectedRewardIndex ?? 0)),
            new OpenNpcDialogCommand(NpcId), IsDialogChanged: true);
    }

    public NpcDialogStep ConfirmQuestPage()
    {
        return QuestPage?.State == NpcDialogQuestState.New ? AcceptQuest() : CompleteQuest();
    }

    public bool Back()
    {
        if (!IsOpen || IsWaiting || QuestPage == null)
        {
            return false;
        }

        QuestPage = null;
        SelectedRewardIndex = null;
        _focusedRowIndex = _selectedQuestIndex;

        return true;
    }

    public bool StopWaiting()
    {
        if (!IsOpen || !IsWaiting || _isQuestActionSent)
        {
            return false;
        }

        IsWaiting = false;

        return true;
    }

    public NpcDialogStep SelectOption(int index)
    {
        if (!IsOpen || IsWaiting || QuestPage != null || index < 0 || index >= Options.Count)
        {
            return NpcDialogStep.None;
        }

        _focusedRowIndex = Quests.Count + index;

        if (Options[index].Address is { } address)
        {
            return IsWebAddress(address)
                ? new NpcDialogStep(AddressToConfirm: address, IsDialogChanged: true)
                : NpcDialogStep.None;
        }

        StartWaiting();

        return new NpcDialogStep(new SelectNpcDialogOptionCommand(NpcId, _pageId, (byte)index),
            IsDialogChanged: true);
    }

    public NpcDialogStep SelectFocusedRow()
    {
        if (FocusedQuestIndex is { } questIndex)
        {
            return SelectQuest(questIndex);
        }

        return FocusedOptionIndex is { } optionIndex ? SelectOption(optionIndex) : NpcDialogStep.None;
    }

    public NpcDialogStep FollowLink(int partIndex, string currentMapName, Func<Vector2, int> findAreaIdAt,
        LinkPlaceLookup places)
    {
        return FollowPart(QuestPage?.TextParts ?? TextParts, partIndex, currentMapName, findAreaIdAt, places);
    }

    public NpcDialogStep FollowObjectiveLink(int objectiveIndex, int partIndex, string currentMapName,
        Func<Vector2, int> findAreaIdAt, LinkPlaceLookup places)
    {
        var objectives = QuestPage?.Details.Objectives ?? [];

        return objectiveIndex >= 0 && objectiveIndex < objectives.Count
            ? FollowPart(MarkupParser.Parse(objectives[objectiveIndex].Text), partIndex, currentMapName, findAreaIdAt,
                places)
            : NpcDialogStep.None;
    }

    private NpcDialogStep FollowPart(IReadOnlyList<MarkupPart> parts, int partIndex, string currentMapName,
        Func<Vector2, int> findAreaIdAt, LinkPlaceLookup places)
    {
        if (!IsOpen || partIndex < 0 || partIndex >= parts.Count || !LinkPlaceLookup.IsPlaceLink(parts[partIndex]))
        {
            return NpcDialogStep.None;
        }

        var part = parts[partIndex];

        return places.IsOnMap(part, currentMapName, findAreaIdAt)
            ? new NpcDialogStep(WalkTarget: part.Point)
            : new NpcDialogStep(IsTargetOnOtherMap: true);
    }

    public void MoveFocus(int step)
    {
        var rowCount = Quests.Count + Options.Count;

        if (!IsOpen || IsWaiting || QuestPage != null || rowCount == 0)
        {
            return;
        }

        _focusedRowIndex = _focusedRowIndex is { } index
            ? Math.Clamp(index + step, 0, rowCount - 1)
            : step > 0 ? 0 : rowCount - 1;
    }

    public void Close()
    {
        IsOpen = false;
        IsWaiting = false;
    }

    public void CloseByServer(NpcDialogClosedEvent closed)
    {
        if (closed.NpcId == NpcId)
        {
            Close();
        }
    }

    public bool CloseByDistance(Vector2 playerPosition, Vector2? npcPosition)
    {
        if (!IsOpen || npcPosition is not { } position || IsInRange(playerPosition, position))
        {
            return false;
        }

        Close();

        return true;
    }

    public bool CloseByTimeout(TimeSpan elapsed)
    {
        if (!IsOpen || !IsWaiting)
        {
            return false;
        }

        _waitTime += elapsed;

        if (_waitTime < WaitTimeout)
        {
            return false;
        }

        Close();

        return true;
    }

    [GeneratedRegex(@"\s*_\s*")]
    private static partial Regex LegacyLineBreak();

    private string CleanText(string text)
    {
        return JoinLegacyLines(RemoveNamePrefix(text, _npcFullName, NpcName));
    }

    private void StartWaiting()
    {
        IsWaiting = true;
        _waitTime = TimeSpan.Zero;
    }

    private void StartQuestAction()
    {
        StartWaiting();
        _isQuestActionSent = true;
    }

    private static string JoinLegacyLines(string text)
    {
        return LegacyLineBreak().Replace(text, " ").Trim();
    }

    private static int QuestOrder(NpcDialogQuestState state)
    {
        return state switch
        {
            NpcDialogQuestState.Ready => 0,
            NpcDialogQuestState.New => 1,
            _ => 2
        };
    }

    private static NpcDialogOption ParseOption(string option)
    {
        if (option.Length == 0 || option[0] != LinkOptionStart)
        {
            return new NpcDialogOption(option, null);
        }

        var text = option[1..];
        var addressStart = text.IndexOf(LinkAddressStart, StringComparison.Ordinal);

        return addressStart < 0
            ? new NpcDialogOption(text, null)
            : new NpcDialogOption(text[..addressStart].Trim(), text[addressStart..]);
    }

    private static bool IsWebAddress(string address)
    {
        return Uri.TryCreate(address, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }

    private static string RemoveNamePrefix(string text, params string[] npcNames)
    {
        foreach (var npcName in npcNames)
        {
            var prefix = npcName + NamePrefixEnd;

            if (npcName.Length > 0 && text.StartsWith(prefix, StringComparison.Ordinal))
            {
                return text[prefix.Length..].TrimStart();
            }
        }

        return text;
    }

    private record PageQuest(NpcDialogQuest Quest, byte PageIndex);
}
