using System.Collections.Generic;
using System.Linq;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Messages.Quests.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Quests;

public class QuestProgressAnnouncer(ItemTable items, CharacterTable characters)
{
    private readonly List<HeldText> _heldTexts = [];

    public LocalizedText? Receive(QuestProgressChangedEvent progress, CharacterState? attackTarget)
    {
        var text = CreateProgressText(progress);

        if (progress.Kind != QuestObjectiveKind.Kill || attackTarget is not { IsDead: false } target)
        {
            return text;
        }

        _heldTexts.Add(new HeldText(target.WorldId, text));

        return null;
    }

    public IReadOnlyList<LocalizedText> Release(uint worldId)
    {
        var released = _heldTexts.Where(held => held.WorldId == worldId).Select(held => held.Text).ToList();

        _heldTexts.RemoveAll(held => held.WorldId == worldId);

        return released;
    }

    public void Clear()
    {
        _heldTexts.Clear();
    }

    private LocalizedText CreateProgressText(QuestProgressChangedEvent progress)
    {
        var isKill = progress.Kind == QuestObjectiveKind.Kill;
        var name = isKill
            ? characters.TryGetById(progress.TargetId, out var character) ? character.Name : null
            : items.TryGetById(progress.TargetId, out var item) ? item.Name : null;
        var arguments = new Dictionary<string, object>
        {
            ["current"] = progress.CurrentCount,
            ["count"] = progress.Count
        };

        if (name == null)
        {
            return new LocalizedText(isKill ? "quest.progress.unknown-kill" : "quest.progress.unknown-item", arguments);
        }

        arguments["name"] = name;

        return new LocalizedText(isKill ? "quest.progress.kill" : "quest.progress.item", arguments);
    }

    private record HeldText(uint WorldId, LocalizedText Text);
}
