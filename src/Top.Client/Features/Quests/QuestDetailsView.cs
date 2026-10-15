using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.NpcDialogs;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Data;
using Top.Client.Messages.Quests.Data;
using Top.Client.Rendering.Textures;
using Top.Client.UI.Localization;
using Top.Contracts;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;

namespace Top.Client.Features.Quests;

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
    public delegate void RewardSelectedEventHandler(int index);

    [Export] public Label StateLabel { get; set; } = null!;

    [Export] public Label TitleLabel { get; set; } = null!;

    [Export] public QuestText QuestText { get; set; } = null!;

    [Export] public ObjectiveList Objectives { get; set; } = null!;

    [Export] public Control RewardSection { get; set; } = null!;

    [Export] public Label RewardHeader { get; set; } = null!;

    [Export] public Container Rewards { get; set; } = null!;

    [Export] public ItemTooltipGroup Tooltip { get; set; } = null!;

    [Export] public PackedScene RewardRowScene { get; set; } = null!;

    public override void _Ready()
    {
        QuestText.LinkClicked += partIndex => EmitSignal(SignalName.LinkClicked, partIndex);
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
        QuestText.ShowParts(content.TextParts);

        SetObjectives(content);
        SetRewards(content);
    }

    public void FlashObjective(int index)
    {
        Objectives.Flash(index);
    }

    private void SetObjectives(QuestDetailsContent content)
    {
        var lines = content.Details.Objectives.Count > 0
            ? ObjectiveLine.Map(content.Details.Objectives, _itemTable, _characterTable)
            : [new ObjectiveLine(null, _localizer.Text("quest.objectives.none"), 0, 0)];

        Objectives.SetObjectives(lines, content.IsProgressHidden);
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
                    item != null ? ItemTooltipMapper.RarityOf(item, NewBagItem(item, reward.Count)) : null,
                    item != null ? _itemTooltipMapper.GemColorOf(item) : null);
                break;
            case QuestRewardKind.Money:
                row.SetAmount(null, FormatAmount(reward.Value));
                break;
            default:
                row.SetAmount(_localizer.Text(reward.Kind switch
                {
                    QuestRewardKind.Fame => "quest.reward.fame",
                    QuestRewardKind.TradeTax => "quest.reward.trade-tax",
                    _ => "quest.reward.fairy-experience"
                }), FormatAmount(reward.Value));
                break;
        }
    }

    private void SetTooltip(RewardRow row, QuestReward reward)
    {
        if (reward.Kind != QuestRewardKind.Item || _player == null
                                                 || !_itemTable.TryGetById(reward.Value, out var item))
        {
            Tooltip.Hide();

            return;
        }

        var description = _itemTooltipMapper.Map(item, NewBagItem(item, reward.Count), ItemPlace.Bag, _player,
            DateTimeOffset.UtcNow);

        Tooltip.ShowItem(description, [], row.GetGlobalRect());
    }

    private static BagItem NewBagItem(ItemEntry item, int count)
    {
        var durability = (int)(item.Durability?.Max ?? 0f);
        var energy = (int)(item.Energy?.Max ?? 0f);

        return new BagItem(item.Id, item.RequiredLevel, count, durability, durability, energy, energy, 0,
            IsValid: true, IsTradable: true, IsLocked: false, 0, 0, 0, new Dictionary<CharacterStat, float>());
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
