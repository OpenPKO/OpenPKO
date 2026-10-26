using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.NpcDialogs;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Quests.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Client.UI.Popups;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Quests;

namespace Top.Client.Features.Quests;

public partial class QuestWindow : WindowFrame
{
    private const int MaximumQuestCount = 10;

    private static readonly QuestKind[] GroupOrder = [QuestKind.Normal, QuestKind.History, QuestKind.Guild];

    private Localizer _localizer = null!;

    private QuestTable _questTable = null!;

    private int? _selectedQuestId;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void QuestSelectedEventHandler(int questId);

    [Signal]
    public delegate void AbandonConfirmedEventHandler(int questId);

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container Groups { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public QuestDetailsView QuestDetails { get; set; } = null!;

    [Export] public Button AbandonButton { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene SectionHeaderScene { get; set; } = null!;

    [Export] public PackedScene QuestRowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        AbandonButton.Pressed += ConfirmAbandon;
        QuestDetails.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        ConfirmPopup.Confirmed += () =>
        {
            if (_selectedQuestId is { } questId)
            {
                EmitSignal(SignalName.AbandonConfirmed, questId);
            }
        };
        VisibilityChanged += () =>
        {
            if (!Visible)
            {
                ConfirmPopup.Hide();
            }
        };
    }

    public void Setup(Localizer localizer, ItemTable items, CharacterTable characters,
        ItemTooltipMapper itemTooltipMapper, TextureCache textures, QuestTable quests)
    {
        _localizer = localizer;
        _questTable = quests;

        QuestDetails.Setup(localizer, items, characters, itemTooltipMapper, textures);
    }

    public void SetPlayer(CharacterState player)
    {
        QuestDetails.SetPlayer(player);
    }

    public string NameOf(int questId)
    {
        return _questTable.TryGetById(questId, out var entry)
            ? entry.Name
            : _localizer.Text("quest-log.unknown-name", new Dictionary<string, object> { ["id"] = questId });
    }

    public void SetLog(QuestLog log)
    {
        _selectedQuestId = log.SelectedQuestId;
        Note = _localizer.Text("quest-log.count", new Dictionary<string, object>
        {
            ["count"] = log.Quests.Count.ToString(CultureInfo.InvariantCulture),
            ["maximum"] = MaximumQuestCount.ToString(CultureInfo.InvariantCulture)
        });

        SetGroups(log);
        SetSelectedQuest(log);
    }

    public void FlashObjective(int questId, int objectiveIndex)
    {
        if (questId == _selectedQuestId)
        {
            QuestDetails.FlashObjective(objectiveIndex);
        }
    }

    private void SetGroups(QuestLog log)
    {
        foreach (var child in Groups.GetChildren())
        {
            Groups.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var kind in GroupOrder)
        {
            var quests = log.Quests.Where(quest => KindOf(quest.QuestId) == kind).ToList();

            if (quests.Count == 0)
            {
                continue;
            }

            var header = SectionHeaderScene.Instantiate<Label>();

            header.Text = _localizer.Text(kind switch
            {
                QuestKind.History => "quest-log.group.history",
                QuestKind.Guild => "quest-log.group.guild",
                _ => "quest-log.group.normal"
            });
            Groups.AddChild(header);

            foreach (var quest in quests)
            {
                var row = QuestRowScene.Instantiate<QuestRow>();
                var questId = quest.QuestId;

                Groups.AddChild(row);
                row.SetLoggedQuest(NameOf(questId), quest.State, questId == log.SelectedQuestId);
                row.StatusLabel.Text = _localizer.Text(QuestStateText.Map(quest.State));
                row.Pressed += () => EmitSignal(SignalName.QuestSelected, questId);
            }
        }

        EmptyLabel.Visible = log.Quests.Count == 0;
    }

    private void SetSelectedQuest(QuestLog log)
    {
        var quest = log.SelectedQuestId is { } questId ? log.Find(questId) : null;

        QuestDetails.Visible = quest?.Details != null;
        AbandonButton.Disabled = quest == null;

        if (quest?.Details is not { } details)
        {
            return;
        }

        QuestDetails.SetQuest(new QuestDetailsContent(
            _localizer.Text(QuestStateText.Map(quest.State)),
            quest.Title ?? NameOf(quest.QuestId),
            NpcDialog.ParseServerText(details.Text),
            details));
    }

    private QuestKind KindOf(int questId)
    {
        return _questTable.TryGetById(questId, out var entry) ? entry.Kind : QuestKind.Normal;
    }

    private void ConfirmAbandon()
    {
        if (_selectedQuestId is not { } questId)
        {
            return;
        }

        ConfirmPopup.Open(_localizer.Text("quest-log.abandon.title"),
            _localizer.Text("quest-log.abandon.question", new Dictionary<string, object> { ["name"] = NameOf(questId) }),
            _localizer.Text("quest-log.abandon.confirm"), true);
    }
}
