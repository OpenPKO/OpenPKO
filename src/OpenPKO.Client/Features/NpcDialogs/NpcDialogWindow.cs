using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Quests;
using OpenPKO.Client.Messages.NpcDialog.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Popups;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.NpcDialogs;

public partial class NpcDialogWindow : WindowFrame
{
    private const float MaximumBodyHeight = 640f;

    private static readonly Vector2 OpenPosition = new(560f, 170f);

    private Localizer _localizer = null!;

    private bool _hasRows;

    private bool _hasFocusedRow;

    private bool _isQuestPageShown;

    private string _address = string.Empty;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void OptionSelectedEventHandler(int index);

    [Signal]
    public delegate void QuestSelectedEventHandler(int index);

    [Signal]
    public delegate void FocusMoveRequestedEventHandler(int step);

    [Signal]
    public delegate void FocusedRowSelectRequestedEventHandler();

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    [Signal]
    public delegate void ObjectiveLinkClickedEventHandler(int objectiveIndex, int partIndex);

    [Signal]
    public delegate void RewardSelectedEventHandler(int index);

    [Signal]
    public delegate void BackRequestedEventHandler();

    [Signal]
    public delegate void QuestPageConfirmedEventHandler();

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public ScrollContainer Scroll { get; set; } = null!;

    [Export] public Control Content { get; set; } = null!;

    [Export] public Control TextSection { get; set; } = null!;

    [Export] public QuestText QuestText { get; set; } = null!;

    [Export] public Control QuestSection { get; set; } = null!;

    [Export] public Container QuestRows { get; set; } = null!;

    [Export] public Control OptionSection { get; set; } = null!;

    [Export] public Container OptionRows { get; set; } = null!;

    [Export] public Control QuestPage { get; set; } = null!;

    [Export] public QuestDetailsView QuestDetails { get; set; } = null!;

    [Export] public Button BackButton { get; set; } = null!;

    [Export] public Button PrimaryButton { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene ChoiceRowScene { get; set; } = null!;

    [Export] public PackedScene QuestRowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        QuestText.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        QuestDetails.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        QuestDetails.ObjectiveLinkClicked += (objectiveIndex, partIndex) =>
            EmitSignal(SignalName.ObjectiveLinkClicked, objectiveIndex, partIndex);
        QuestDetails.RewardSelected += index => EmitSignal(SignalName.RewardSelected, index);
        BackButton.Pressed += () => EmitSignal(SignalName.BackRequested);
        PrimaryButton.Pressed += () => EmitSignal(SignalName.QuestPageConfirmed);
        Content.MinimumSizeChanged += () => Callable.From(FitBody).CallDeferred();
        ConfirmPopup.Confirmed += () => OS.ShellOpen(_address);
        VisibilityChanged += CloseConfirmPopup;
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (!Visible)
        {
            return;
        }

        if (_isQuestPageShown)
        {
            if (!received.IsActionPressed(InputActionName.Accept))
            {
                return;
            }

            EmitSignal(SignalName.QuestPageConfirmed);
        }
        else if (!_hasRows)
        {
            return;
        }
        else if (received.IsActionPressed(InputActionName.Up))
        {
            EmitSignal(SignalName.FocusMoveRequested, -1);
        }
        else if (received.IsActionPressed(InputActionName.Down))
        {
            EmitSignal(SignalName.FocusMoveRequested, 1);
        }
        else if (received.IsActionPressed(InputActionName.Accept) && _hasFocusedRow)
        {
            EmitSignal(SignalName.FocusedRowSelectRequested);
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    public void Setup(Localizer localizer, ItemTable items, CharacterTable characters,
        ItemTooltipMapper itemTooltipMapper, TextureCache textures)
    {
        _localizer = localizer;

        QuestDetails.Setup(localizer, items, characters, itemTooltipMapper, textures);
    }

    public void SetPlayer(CharacterState player)
    {
        QuestDetails.SetPlayer(player);
    }

    public void ShowDialog(NpcDialog dialog)
    {
        if (!dialog.IsOpen)
        {
            Hide();

            return;
        }

        Title = dialog.NpcName;
        Note = dialog.NpcRole;

        if (dialog.QuestPage is { } questPage)
        {
            ShowQuestPage(dialog, questPage);
        }
        else
        {
            ShowTalkPage(dialog);
        }

        if (Visible)
        {
            return;
        }

        Show();
        PlaceAt(OpenPosition);
    }

    public void ConfirmAddress(string address)
    {
        _address = address;

        ConfirmPopup.Open(_localizer.Text("npc-dialog.link.title"),
            _localizer.Text("npc-dialog.link.question", new Dictionary<string, object> { ["address"] = address }),
            _localizer.Text("npc-dialog.link.confirm"), false);
    }

    private static string FindQuestStateTextKey(NpcDialogQuestState state)
    {
        return state switch
        {
            NpcDialogQuestState.Ready => "npc-dialog.quest.ready",
            NpcDialogQuestState.New => "npc-dialog.quest.new",
            _ => "npc-dialog.quest.in-progress"
        };
    }

    private static string FindQuestPageTitleKey(NpcDialogQuestState state)
    {
        return state switch
        {
            NpcDialogQuestState.Ready => "npc-dialog.quest-page.ready",
            NpcDialogQuestState.New => "npc-dialog.quest-page.new",
            _ => "npc-dialog.quest-page.in-progress"
        };
    }

    private void ShowTalkPage(NpcDialog dialog)
    {
        var isPageChanged = _isQuestPageShown;

        _isQuestPageShown = false;
        TextSection.Visible = true;
        QuestPage.Visible = false;
        Footer.Visible = false;
        QuestText.SetParts(dialog.TextParts);

        ShowQuests(dialog);
        ShowOptions(dialog);

        _hasRows = dialog.Quests.Count + dialog.Options.Count > 0;
        _hasFocusedRow = dialog.FocusedQuestIndex is not null || dialog.FocusedOptionIndex is not null;

        if (FindFocusedRow(dialog) is { } focused)
        {
            Callable.From(() => Scroll.EnsureControlVisible(focused)).CallDeferred();
        }
        else if (!dialog.IsWaiting || isPageChanged)
        {
            Scroll.ScrollVertical = 0;
        }
    }

    private void ShowQuestPage(NpcDialog dialog, NpcDialogQuestPage questPage)
    {
        var isPageChanged = !_isQuestPageShown;
        var isNew = questPage.State == NpcDialogQuestState.New;

        _isQuestPageShown = true;
        _hasRows = false;
        _hasFocusedRow = false;
        TextSection.Visible = false;
        QuestSection.Visible = false;
        OptionSection.Visible = false;
        QuestPage.Visible = true;
        Footer.Visible = true;

        QuestDetails.SetQuest(new QuestDetailsContent(_localizer.Text(FindQuestPageTitleKey(questPage.State)),
            questPage.Title, questPage.TextParts, questPage.Details, IsProgressHidden: isNew,
            CanSelectRewards: dialog.CanSelectRewards && !dialog.IsWaiting,
            SelectedRewardIndex: dialog.SelectedRewardIndex));

        PrimaryButton.Text = _localizer.Text(isNew ? "npc-dialog.accept" : "npc-dialog.complete");
        PrimaryButton.Disabled = isNew ? !dialog.CanAccept : !dialog.CanComplete;
        BackButton.Disabled = dialog.IsWaiting;

        if (isPageChanged)
        {
            Scroll.ScrollVertical = 0;
        }
    }

    private void ShowQuests(NpcDialog dialog)
    {
        var rows = FitRows<QuestRow>(QuestRows, QuestRowScene, dialog.Quests.Count,
            row => row.Pressed += () => EmitSignal(SignalName.QuestSelected, row.GetIndex()));

        for (var index = 0; index < rows.Count; index++)
        {
            var quest = dialog.Quests[index];

            rows[index].SetQuest(quest, !dialog.IsWaiting);
            rows[index].IsFocused = dialog.FocusedQuestIndex == index;
            _localizer.Bind(rows[index].StatusLabel, Label.PropertyName.Text, FindQuestStateTextKey(quest.State));
        }

        QuestSection.Visible = rows.Count > 0;
    }

    private void ShowOptions(NpcDialog dialog)
    {
        var rows = FitRows<ChoiceRow>(OptionRows, ChoiceRowScene, dialog.Options.Count,
            row => row.Pressed += () => EmitSignal(SignalName.OptionSelected, row.GetIndex()));

        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].Text = dialog.Options[index].Text;
            rows[index].IsEnabled = !dialog.IsWaiting;
            rows[index].IsFocused = dialog.FocusedOptionIndex == index;
        }

        OptionSection.Visible = rows.Count > 0;
    }

    private Control? FindFocusedRow(NpcDialog dialog)
    {
        if (dialog.FocusedQuestIndex is { } questIndex)
        {
            return QuestRows.GetChild<Control>(questIndex);
        }

        return dialog.FocusedOptionIndex is { } optionIndex ? OptionRows.GetChild<Control>(optionIndex) : null;
    }

    private static List<TRow> FitRows<TRow>(Container rows, PackedScene rowScene, int count, Action<TRow> prepare)
        where TRow : NpcDialogRow
    {
        while (rows.GetChildCount() > count)
        {
            var last = rows.GetChild(rows.GetChildCount() - 1);

            rows.RemoveChild(last);
            last.QueueFree();
        }

        while (rows.GetChildCount() < count)
        {
            var row = rowScene.Instantiate<TRow>();

            prepare(row);
            rows.AddChild(row);
        }

        return rows.GetChildren().Cast<TRow>().ToList();
    }

    private void CloseConfirmPopup()
    {
        if (!Visible)
        {
            ConfirmPopup.Hide();
        }
    }

    private void FitBody()
    {
        Scroll.CustomMinimumSize = new Vector2(0f, Mathf.Min(Content.GetCombinedMinimumSize().Y, MaximumBodyHeight));

        ResetSize();
        PlaceAt(Position);
    }
}
