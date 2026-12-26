using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.NpcDialogs;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Quests.Data;
using OpenPKO.Client.Rendering.Textures;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.Quests;

public partial class QuestDetailsView : VBoxContainer
{
    private Localizer _localizer = null!;

    private ItemTable _itemTable = null!;

    private CharacterTable _characterTable = null!;

    private ItemTooltipMapper _itemTooltipMapper = null!;

    private TextureCache _textureCache = null!;

    private CharacterState? _player;

    [Signal]
    public delegate void LinkClickedEventHandler(int partIndex);

    [Signal]
    public delegate void ObjectiveLinkClickedEventHandler(int objectiveIndex, int partIndex);

    [Signal]
    public delegate void RewardSelectedEventHandler(int index);

    [Export] public Label StateLabel { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public QuestText QuestText { get; set; } = null!;

    [Export] public Control ObjectiveSection { get; set; } = null!;

    [Export] public ObjectiveList Objectives { get; set; } = null!;

    [Export] public Control RewardSection { get; set; } = null!;

    [Export] public Label RewardHeader { get; set; } = null!;

    [Export] public Container Rewards { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene RewardRowScene { get; set; } = null!;

    public override void _Ready()
    {
        QuestText.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
        Objectives.LinkClicked += (objectiveIndex, partIndex) =>
            EmitSignal(SignalName.ObjectiveLinkClicked, objectiveIndex, partIndex);
        VisibilityChanged += () => Tooltip.Hide();
    }

    public void Setup(Localizer localizer, ItemTable items, CharacterTable characters,
        ItemTooltipMapper itemTooltipMapper, TextureCache textures)
    {
        _localizer = localizer;
        _itemTable = items;
        _characterTable = characters;
        _itemTooltipMapper = itemTooltipMapper;
        _textureCache = textures;

        Objectives.Setup(localizer);
        Tooltip.Setup(localizer);
    }

    public void SetPlayer(CharacterState player)
    {
        _player = player;
    }

    public void SetQuest(QuestDetailsContent content)
    {
        StateLabel.Text = content.State;
        TitleLabel.Text = content.Title;
        QuestText.SetParts(content.TextParts);

        SetObjectives(content);
        SetRewards(content);
    }

    public void FlashObjective(int index)
    {
        Objectives.Flash(index);
    }

    public void StopFlashes()
    {
        Objectives.StopFlashes();
    }

    private void SetObjectives(QuestDetailsContent content)
    {
        ObjectiveSection.Visible = content.Details.Objectives.Count > 0;
        Objectives.SetObjectives(ObjectiveLine.Map(content.Details.Objectives, _itemTable, _characterTable),
            content.IsProgressHidden);
    }

    private void SetRewards(QuestDetailsContent content)
    {
        var rewards = content.Details.Rewards;
        var shownCount = 0;

        while (Rewards.GetChildCount() > 0)
        {
            var last = Rewards.GetChild(Rewards.GetChildCount() - 1);

            Rewards.RemoveChild(last);
            last.QueueFree();
        }

        for (var index = 0; index < rewards.Count; index++)
        {
            if (rewards[index].Kind == QuestRewardKind.Unknown)
            {
                continue;
            }

            var reward = rewards[index];
            var rewardIndex = index;
            var row = RewardRowScene.Instantiate<RewardRow>();

            Rewards.AddChild(row);
            row.Setup(_textureCache);
            SetReward(row, reward);
            row.SetSelection(content.CanSelectRewards, content.SelectedRewardIndex == rewardIndex);
            row.Pressed += () => EmitSignal(SignalName.RewardSelected, rewardIndex);
            row.MouseEntered += () => SetTooltip(row, reward);
            row.FocusEntered += () => SetTooltip(row, reward);
            row.MouseExited += Tooltip.Hide;
            row.FocusExited += Tooltip.Hide;
            shownCount++;
        }

        RewardHeader.Text = _localizer.Text(content.Details.RewardMode == QuestRewardMode.SelectOne
            ? "quest.rewards.select-one"
            : "quest.rewards.title");
        RewardSection.Visible = shownCount > 0;
    }

    private void SetReward(RewardRow row, QuestReward reward)
    {
        switch (reward.Kind)
        {
            case QuestRewardKind.Item:
                var item = _itemTable.TryGetById(reward.Value, out var entry) ? entry : null;

                row.SetItem(item,
                    item?.Name ?? _localizer.Text("quest.reward.unknown-item", Numbered("id", reward.Value)),
                    _localizer.Text("quest.reward.count", Numbered("count", reward.Count)),
                    item != null
                        ? ItemTooltipMapper.RarityOf(item, ItemTooltipMapper.CreateBagItem(item, reward.Count))
                        : null,
                    item != null ? _itemTooltipMapper.GemColorOf(item) : null);
                break;
            case QuestRewardKind.Money:
                row.SetAmount(null, FormatAmount(reward.Value));
                break;
            case QuestRewardKind.Fame:
                row.SetAmount(_localizer.Text("quest.reward.fame"), FormatAmount(reward.Value));
                break;
            case QuestRewardKind.TradeTax:
                row.SetAmount(_localizer.Text("quest.reward.trade-tax"), FormatRandomAmount(reward.Value, reward.Count));
                break;
            default:
                row.SetAmount(_localizer.Text("quest.reward.fairy-experience"),
                    FormatRandomAmount(reward.Value, reward.Count));
                break;
        }
    }

    private string FormatRandomAmount(int baseAmount, int randomRange)
    {
        if (randomRange <= 1)
        {
            return FormatAmount(baseAmount);
        }

        return _localizer.Text("quest.reward.range", new Dictionary<string, object>
        {
            ["minimum"] = FormatAmount(baseAmount),
            ["maximum"] = FormatAmount(baseAmount + randomRange - 1)
        });
    }

    private void SetTooltip(RewardRow row, QuestReward reward)
    {
        if (reward.Kind != QuestRewardKind.Item || _player == null
                                                 || !_itemTable.TryGetById(reward.Value, out var item))
        {
            Tooltip.Hide();

            return;
        }

        var description = _itemTooltipMapper.Map(item, ItemTooltipMapper.CreateBagItem(item, reward.Count),
            ItemPlace.Bag, _player, DateTimeOffset.UtcNow);

        Tooltip.ShowItem(description, [], row.GetGlobalRect());
    }

    private static string FormatAmount(int amount)
    {
        return amount.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static Dictionary<string, object> Numbered(string name, int value)
    {
        return new Dictionary<string, object> { [name] = value };
    }
}
