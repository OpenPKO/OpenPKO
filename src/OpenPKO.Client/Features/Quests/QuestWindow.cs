using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Quests;

namespace OpenPKO.Client.Features.Quests;

public partial class QuestWindow : WindowFrame
{
    private const int MaximumQuestCount = 10;

    private static readonly QuestKind[] GroupOrder = [QuestKind.Normal, QuestKind.History, QuestKind.Guild];

    private Localizer _localizer = null!;

    private QuestTable _questTable = null!;

    private int? _selectedQuestId;

    private int? _shownQuestId;

    private string _selectedQuestName = string.Empty;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void QuestSelectedEventHandler(int questId);

    [Signal]
    public delegate void AbandonConfirmedEventHandler(int questId);

    [Signal]
    public delegate void PinToggledEventHandler(int questId);

    [Signal]
    public delegate void AutoPinToggledEventHandler(bool isOn);

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    [Signal]
    public delegate void ObjectiveLinkClickedEventHandler(int questId, int objectiveIndex, int partIndex);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public Container Groups { get; set; } = null!;

    [Export] public Label EmptyLabel { get; set; } = null!;

    [Export] public QuestDetailsView QuestDetails { get; set; } = null!;

    [Export] public Button AbandonButton { get; set; } = null!;

    [Export] public Button PinButton { get; set; } = null!;

    [Export] public CheckBox AutoPinCheckBox { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene SectionHeaderScene { get; set; } = null!;

    [Export] public PackedScene QuestRowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        AbandonButton.Pressed += ConfirmAbandon;
        PinButton.Pressed += () =>
        {
            if (_selectedQuestId is { } questId)
            {
                EmitSignal(SignalName.PinToggled, questId);
            }
        };
        AutoPinCheckBox.Toggled += isOn => EmitSignal(SignalName.AutoPinToggled, isOn);
        QuestDetails.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        QuestDetails.ObjectiveLinkClicked += (objectiveIndex, partIndex) =>
        {
            if (_selectedQuestId is { } questId)
            {
                EmitSignal(SignalName.ObjectiveLinkClicked, questId, objectiveIndex, partIndex);
            }
        };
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

    public override void Toggle()
    {
        base.Toggle();

        if (Visible && _selectedQuestId is { } questId)
        {
            EmitSignal(SignalName.QuestSelected, questId);
        }
    }

    public string? FindName(LoggedQuest quest)
    {
        return _questTable.TryGetById(quest.QuestId, out var entry) ? entry.Name : quest.Title;
    }

    public void SetLog(QuestLog log, QuestPins pins)
    {
        _selectedQuestId = log.SelectedQuestId;
        Note = _localizer.Text("quest-log.count", new Dictionary<string, object>
        {
            ["count"] = log.Quests.Count.ToString(CultureInfo.InvariantCulture),
            ["maximum"] = MaximumQuestCount.ToString(CultureInfo.InvariantCulture)
        });

        SetGroups(log, pins);
        SetSelectedQuest(log, pins);
        EmptyLabel.Visible = !log.Quests.Any(quest => FindName(quest) != null);
        AutoPinCheckBox.SetPressedNoSignal(pins.IsAutoPinOn);
    }

    public void FlashObjective(int questId, int objectiveIndex)
    {
        if (questId == _selectedQuestId)
        {
            QuestDetails.FlashObjective(objectiveIndex);
        }
    }

    private void SetGroups(QuestLog log, QuestPins pins)
    {
        foreach (var child in Groups.GetChildren())
        {
            Groups.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var kind in GroupOrder)
        {
            var quests = log.Quests.Where(quest => KindOf(quest.QuestId) == kind && FindName(quest) != null).ToList();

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
                row.SetLoggedQuest(FindName(quest)!, quest.State, questId == log.SelectedQuestId,
                    pins.IsPinned(questId));
                row.StatusLabel.Text = _localizer.Text(QuestStateText.Map(quest.State));
                row.Pressed += () => EmitSignal(SignalName.QuestSelected, questId);
            }
        }
    }

    private void SetSelectedQuest(QuestLog log, QuestPins pins)
    {
        var selected = log.SelectedQuestId is { } questId ? log.Find(questId) : null;
        var quest = selected != null && FindName(selected) != null ? selected : null;
        var isPinned = quest != null && pins.IsPinned(quest.QuestId);

        _selectedQuestName = quest != null ? FindName(quest)! : string.Empty;

        QuestDetails.Visible = quest?.Details != null;
        AbandonButton.Disabled = quest == null;
        PinButton.Text = _localizer.Text(isPinned ? "quest-log.unpin" : "quest-log.pin");
        PinButton.Disabled = quest == null || (!isPinned && !pins.CanPin(quest.QuestId));

        if (quest?.QuestId != _shownQuestId)
        {
            QuestDetails.StopFlashes();
            _shownQuestId = quest?.QuestId;
        }

        if (quest?.Details is not { } details)
        {
            return;
        }

        QuestDetails.SetQuest(new QuestDetailsContent(
            _localizer.Text(QuestStateText.Map(quest.State)),
            quest.Title ?? _selectedQuestName,
            NpcDialog.ParseServerText(details.Text),
            details));
    }

    private QuestKind KindOf(int questId)
    {
        return _questTable.TryGetById(questId, out var entry) ? entry.Kind : QuestKind.Normal;
    }

    private void ConfirmAbandon()
    {
        if (_selectedQuestName.Length == 0)
        {
            return;
        }

        ConfirmPopup.Open(_localizer.Text("quest-log.abandon.title"),
            _localizer.Text("quest-log.abandon.question",
                new Dictionary<string, object> { ["name"] = _selectedQuestName }),
            _localizer.Text("quest-log.abandon.confirm"), true);
    }
}
