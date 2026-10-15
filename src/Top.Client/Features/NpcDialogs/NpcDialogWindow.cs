using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Messages.NpcDialog.Data;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Client.UI.Popups;

namespace Top.Client.Features.NpcDialogs;

public partial class NpcDialogWindow : WindowFrame
{
    private const float MaximumBodyHeight = 640f;

    private static readonly Vector2 OpenPosition = new(560f, 170f);

    private Localizer _localizer = null!;

    private bool _hasOptions;

    private bool _hasFocusedOption;

    private string _address = string.Empty;

    [Signal]
    public delegate void CloseRequestedEventHandler();

    [Signal]
    public delegate void OptionSelectedEventHandler(int index);

    [Signal]
    public delegate void FocusMoveRequestedEventHandler(int step);

    [Signal]
    public delegate void FocusedOptionSelectRequestedEventHandler();

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    [Export] public Button CloseButton { get; set; } = null!;

    [Export] public ScrollContainer Scroll { get; set; } = null!;

    [Export] public Control Content { get; set; } = null!;

    [Export] public QuestText QuestText { get; set; } = null!;

    [Export] public Control QuestSection { get; set; } = null!;

    [Export] public Container QuestRows { get; set; } = null!;

    [Export] public Control OptionSection { get; set; } = null!;

    [Export] public Container OptionRows { get; set; } = null!;

    [Export] public ConfirmPopup ConfirmPopup { get; set; } = null!;

    [Export] public PackedScene ChoiceRowScene { get; set; } = null!;

    [Export] public PackedScene QuestRowScene { get; set; } = null!;

    public override void _Ready()
    {
        base._Ready();

        CloseButton.Pressed += () => EmitSignal(SignalName.CloseRequested);
        QuestText.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        Content.MinimumSizeChanged += () => Callable.From(FitBody).CallDeferred();
        ConfirmPopup.Confirmed += () => OS.ShellOpen(_address);
        VisibilityChanged += CloseConfirmPopup;
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (!Visible || !_hasOptions)
        {
            return;
        }

        if (received.IsActionPressed("ui_up"))
        {
            EmitSignal(SignalName.FocusMoveRequested, -1);
        }
        else if (received.IsActionPressed("ui_down"))
        {
            EmitSignal(SignalName.FocusMoveRequested, 1);
        }
        else if (received.IsActionPressed("ui_accept") && _hasFocusedOption)
        {
            EmitSignal(SignalName.FocusedOptionSelectRequested);
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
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
        QuestText.ShowParts(dialog.TextParts);

        ShowQuests(dialog);
        ShowOptions(dialog);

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

    private void ShowQuests(NpcDialog dialog)
    {
        var rows = FitRows<QuestRow>(QuestRows, QuestRowScene, dialog.Quests.Count, _ => { });

        for (var index = 0; index < rows.Count; index++)
        {
            var quest = dialog.Quests[index];

            rows[index].ShowQuest(quest, dialog.CanSelectQuests);
            _localizer.Bind(rows[index].StatusLabel, Label.PropertyName.Text, FindQuestStateTextKey(quest.State));
        }

        QuestSection.Visible = rows.Count > 0;
    }

    private void ShowOptions(NpcDialog dialog)
    {
        var rows = FitRows<NpcDialogRow>(OptionRows, ChoiceRowScene, dialog.Options.Count,
            row => row.Pressed += () => EmitSignal(SignalName.OptionSelected, row.GetIndex()));

        for (var index = 0; index < rows.Count; index++)
        {
            rows[index].Text = dialog.Options[index].Text;
            rows[index].IsEnabled = !dialog.IsWaiting;
            rows[index].IsFocused = dialog.FocusedOptionIndex == index;
        }

        _hasOptions = rows.Count > 0;
        _hasFocusedOption = dialog.FocusedOptionIndex is not null;
        OptionSection.Visible = _hasOptions;

        if (dialog.FocusedOptionIndex is { } focused)
        {
            Callable.From(() => Scroll.EnsureControlVisible(rows[focused])).CallDeferred();
        }
        else if (!dialog.IsWaiting)
        {
            Scroll.ScrollVertical = 0;
        }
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
