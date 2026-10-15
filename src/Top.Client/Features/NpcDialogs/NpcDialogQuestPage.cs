using System.Collections.Generic;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.Messages.Quests.Data;

namespace Top.Client.Features.NpcDialogs;

public record NpcDialogQuestPage(
    string Title,
    NpcDialogQuestState State,
    QuestDetails Details,
    IReadOnlyList<MarkupPart> TextParts);
