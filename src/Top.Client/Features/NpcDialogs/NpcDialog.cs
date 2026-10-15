using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Top.Client.Messages.NpcDialog.Commands;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.Messages.NpcDialog.Events;

namespace Top.Client.Features.NpcDialogs;

public partial class NpcDialog
{
    private const float DialogRange = 3f;

    private const string RoleSeparator = " - ";

    private const char NamePrefixEnd = ':';

    private const int MaximumOptionCount = 8;

    private const char LinkOptionStart = '@';

    private const string LinkAddressStart = "http";

    private const char LinkPointStart = '(';

    private const float MaximumLinkCoordinate = 4096f;

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(3);

    private byte _pageId;

    private TimeSpan _waitTime;

    public bool IsOpen { get; private set; }

    public uint NpcId { get; private set; }

    public string NpcName { get; private set; } = string.Empty;

    public string NpcRole { get; private set; } = string.Empty;

    public string Text { get; private set; } = string.Empty;

    public IReadOnlyList<MarkupPart> TextParts { get; private set; } = [];

    public IReadOnlyList<NpcDialogQuest> Quests { get; private set; } = [];

    public IReadOnlyList<NpcDialogOption> Options { get; private set; } = [];

    // TODO: quest pages (#88) make the quests selectable.
    public bool CanSelectQuests => false;

    public bool IsWaiting { get; private set; }

    public int? FocusedOptionIndex { get; private set; }

    public static bool IsInRange(Vector2 playerPosition, Vector2 npcPosition)
    {
        return Vector2.Distance(playerPosition, npcPosition) <= DialogRange;
    }

    public void ShowPage(NpcDialogPageShownEvent shown, string npcFullName)
    {
        var separator = npcFullName.IndexOf(RoleSeparator, StringComparison.Ordinal);

        NpcRole = separator < 0 ? string.Empty : npcFullName[..separator];
        NpcName = separator < 0 ? npcFullName : npcFullName[(separator + RoleSeparator.Length)..];
        NpcId = shown.NpcId;
        Text = LegacyLineBreak().Replace(RemoveNamePrefix(shown.Text, npcFullName, NpcName), " ").Trim();
        TextParts = MarkupParser.Parse(Text);
        Quests = shown.Quests.OrderBy(quest => QuestOrder(quest.State)).ToList();
        Options = shown.Options.Take(MaximumOptionCount).Select(ParseOption).ToList();
        FocusedOptionIndex = null;
        IsWaiting = false;
        IsOpen = true;
        _pageId = shown.PageId;
    }

    public NpcDialogStep SelectOption(int index)
    {
        if (!IsOpen || IsWaiting || index < 0 || index >= Options.Count)
        {
            return NpcDialogStep.None;
        }

        FocusedOptionIndex = index;

        if (Options[index].Address is { } address)
        {
            return IsWebAddress(address)
                ? new NpcDialogStep(AddressToConfirm: address, IsDialogChanged: true)
                : NpcDialogStep.None;
        }

        IsWaiting = true;
        _waitTime = TimeSpan.Zero;

        return new NpcDialogStep(new SelectNpcDialogOptionCommand(NpcId, _pageId, (byte)index),
            IsDialogChanged: true);
    }

    public NpcDialogStep SelectFocusedOption()
    {
        return FocusedOptionIndex is { } index ? SelectOption(index) : NpcDialogStep.None;
    }

    public NpcDialogStep FollowLink(int partIndex, string currentMapName, Func<Vector2, int> findAreaIdAt,
        LinkPlaceLookup places)
    {
        if (!IsOpen || partIndex < 0 || partIndex >= TextParts.Count
            || TextParts[partIndex] is not { Kind: MarkupPartKind.Link, Point: { } point } link
            || point.X > MaximumLinkCoordinate || point.Y > MaximumLinkCoordinate)
        {
            return NpcDialogStep.None;
        }

        var place = link.Text[..link.Text.LastIndexOf(LinkPointStart)].Trim();

        return places.IsOnMap(place, point, currentMapName, findAreaIdAt)
            ? new NpcDialogStep(WalkTarget: point)
            : NpcDialogStep.None;
    }

    public void MoveFocus(int step)
    {
        if (!IsOpen || IsWaiting || Options.Count == 0)
        {
            return;
        }

        FocusedOptionIndex = FocusedOptionIndex is { } index
            ? Math.Clamp(index + step, 0, Options.Count - 1)
            : step > 0 ? 0 : Options.Count - 1;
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
}
