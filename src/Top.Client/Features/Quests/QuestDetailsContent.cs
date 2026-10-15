using System.Collections.Generic;
using Top.Client.Features.NpcDialogs;
using Top.Client.Messages.Quests.Data;

namespace Top.Client.Features.Quests;

public record QuestDetailsContent(
    string State,
    string Title,
    IReadOnlyList<MarkupPart> TextParts,
    QuestDetails Details,
    bool IsProgressHidden = false,
    bool CanSelectRewards = false,
    int? SelectedRewardIndex = null);
