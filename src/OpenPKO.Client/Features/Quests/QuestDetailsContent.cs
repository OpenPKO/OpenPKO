using System.Collections.Generic;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Features.Quests;

public record QuestDetailsContent(
    string State,
    string Title,
    IReadOnlyList<MarkupPart> TextParts,
    QuestDetails Details,
    bool IsProgressHidden = false,
    bool CanSelectRewards = false,
    int? SelectedRewardIndex = null);
