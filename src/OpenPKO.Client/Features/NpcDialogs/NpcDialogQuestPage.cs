using System.Collections.Generic;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.Quests.Data;

namespace OpenPKO.Client.Features.NpcDialogs;

public record NpcDialogQuestPage(
    string Title,
    NpcDialogQuestState State,
    QuestDetails Details,
    IReadOnlyList<MarkupPart> TextParts);
