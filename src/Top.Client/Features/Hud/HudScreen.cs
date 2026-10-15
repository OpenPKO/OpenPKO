using System.Collections.Generic;
using System.Linq;
using Godot;
using Top.Client.Features.Inventory;
using Top.Client.Features.Inventory.Bag;
using Top.Client.Features.Inventory.Tooltip;
using Top.Client.Features.NpcDialogs;
using Top.Client.Features.Party;
using Top.Client.Messages.Inventory.Data;
using Top.Client.Messages.Play.Data;
using Top.Client.Rendering.Models;
using Top.Client.Rendering.Textures;
using Top.Client.UI;
using Top.Client.UI.Localization;
using Top.Contracts.Tables.Characters;
using Top.Contracts.Tables.Items;
using Top.Contracts.Tables.Rigs;

namespace Top.Client.Features.Hud;

public partial class HudScreen : Screen
{
    private const float StackSeparation = 16f;

    private const float FairyFrameMarginBottom = 4f;

    private readonly Dictionary<uint, PartyFrame> _partyFrames = [];

    private readonly List<InviteCard> _inviteCards = [];

    private JobTable _jobTable = null!;

    private CharacterTable _characterTable = null!;

    private ModelFactory _modelFactory = null!;

    private RigTable _rigTable = null!;

    private ItemTable _itemTable = null!;

    private Localizer _localizer = null!;

    [Signal] public delegate void InviteAcceptedEventHandler(uint inviterId);

    [Signal] public delegate void InviteDeclinedEventHandler(uint inviterId);

    [Signal] public delegate void BagLockRequestedEventHandler();

    [Signal] public delegate void BagUnlockRequestedEventHandler(string code);

    [Signal] public delegate void BagItemMoveRequestedEventHandler(int source, int destination);

    [Signal] public delegate void BagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void BagSortRequestedEventHandler(int key);

    [Signal] public delegate void BagItemUseRequestedEventHandler(int source);

    [Signal] public delegate void BagItemEquipRequestedEventHandler(int source);

    [Signal] public delegate void BagItemEquipToSlotRequestedEventHandler(int source, int slot);

    [Signal] public delegate void ItemUnequipRequestedEventHandler(int slot, int destination);

    [Signal] public delegate void TemporaryBagItemTakeRequestedEventHandler(int source, int destination);

    [Signal] public delegate void TemporaryBagItemSplitRequestedEventHandler(int source, int count, int destination);

    [Signal] public delegate void TemporaryBagTakeAllRequestedEventHandler();

    [Signal] public delegate void BagItemDeleteRequestedEventHandler(int source);

    [Signal] public delegate void BagItemThrowRequestedEventHandler(int source, int count);

    [Signal] public delegate void NpcDialogCloseRequestedEventHandler();

    [Signal] public delegate void NpcDialogOptionSelectedEventHandler(int index);

    [Signal] public delegate void NpcDialogFocusMoveRequestedEventHandler(int step);

    [Signal] public delegate void NpcDialogFocusedOptionSelectRequestedEventHandler();

    [Signal] public delegate void NpcDialogLinkClickedEventHandler(int partIndex);

    [Export] public PlayerFrame PlayerFrame { get; set; } = null!;

    [Export] public FairyFrame FairyFrame { get; set; } = null!;

    [Export] public Control Stack { get; set; } = null!;

    [Export] public Control PartyBlock { get; set; } = null!;

    [Export] public Container PartyFrames { get; set; } = null!;

    [Export] public PackedScene PartyFrameScene { get; set; } = null!;

    [Export] public Container InviteCards { get; set; } = null!;

    [Export] public PackedScene InviteCardScene { get; set; } = null!;

    [Export] public InventoryWindow InventoryWindow { get; set; } = null!;

    [Export] public NpcDialogWindow NpcDialogWindow { get; set; } = null!;

    [Export] public Toast Toast { get; set; } = null!;

    public bool IsInventoryOpen => InventoryWindow.Visible;

    public bool IsNpcDialogOpen => NpcDialogWindow.Visible;

    public void Setup(JobTable jobs, ItemTable items, ItemTooltipMapper itemTooltipMapper, TextureCache textures,
        CharacterTable characters, ModelFactory modelFactory, RigTable rigs,
        Localizer localizer)
    {
        _jobTable = jobs;
        _characterTable = characters;
        _modelFactory = modelFactory;
        _rigTable = rigs;
        _itemTable = items;
        _localizer = localizer;

        PlayerFrame.Setup(characters, modelFactory, rigs, items, localizer);
        FairyFrame.Setup(items, textures, localizer);
        InventoryWindow.Setup(items, itemTooltipMapper, textures, localizer);
        NpcDialogWindow.Setup(localizer);
    }

    public override void _Ready()
    {
        InventoryWindow.BagLockRequested += () => EmitSignal(SignalName.BagLockRequested);
        InventoryWindow.BagUnlockRequested += code => EmitSignal(SignalName.BagUnlockRequested, code);
        InventoryWindow.UnlockCodeRejected += error => Toast.ShowMessage(error);
        InventoryWindow.BagItemMoveRequested += (source, destination) =>
            EmitSignal(SignalName.BagItemMoveRequested, source, destination);
        InventoryWindow.BagItemSplitRequested += (source, count, destination) =>
            EmitSignal(SignalName.BagItemSplitRequested, source, count, destination);
        InventoryWindow.BagSortRequested += key => EmitSignal(SignalName.BagSortRequested, key);
        InventoryWindow.BagItemUseRequested += source => EmitSignal(SignalName.BagItemUseRequested, source);
        InventoryWindow.BagItemEquipRequested += source => EmitSignal(SignalName.BagItemEquipRequested, source);
        InventoryWindow.BagItemEquipToSlotRequested += (source, slot) =>
            EmitSignal(SignalName.BagItemEquipToSlotRequested, source, slot);
        InventoryWindow.ItemUnequipRequested += (slot, destination) =>
            EmitSignal(SignalName.ItemUnequipRequested, slot, destination);
        InventoryWindow.TemporaryBagItemTakeRequested += (source, destination) =>
            EmitSignal(SignalName.TemporaryBagItemTakeRequested, source, destination);
        InventoryWindow.TemporaryBagItemSplitRequested += (source, count, destination) =>
            EmitSignal(SignalName.TemporaryBagItemSplitRequested, source, count, destination);
        InventoryWindow.TemporaryBagTakeAllRequested += () => EmitSignal(SignalName.TemporaryBagTakeAllRequested);
        InventoryWindow.BagItemDeleteRequested += source => EmitSignal(SignalName.BagItemDeleteRequested, source);
        InventoryWindow.BagItemThrowRequested += (source, count) =>
            EmitSignal(SignalName.BagItemThrowRequested, source, count);
        NpcDialogWindow.CloseRequested += () => EmitSignal(SignalName.NpcDialogCloseRequested);
        NpcDialogWindow.OptionSelected += index => EmitSignal(SignalName.NpcDialogOptionSelected, index);
        NpcDialogWindow.FocusMoveRequested += step => EmitSignal(SignalName.NpcDialogFocusMoveRequested, step);
        NpcDialogWindow.FocusedOptionSelectRequested +=
            () => EmitSignal(SignalName.NpcDialogFocusedOptionSelectRequested);
        NpcDialogWindow.LinkClicked += partIndex => EmitSignal(SignalName.NpcDialogLinkClicked, partIndex);
    }

    public void SetPlayer(CharacterState player)
    {
        PlayerFrame.ShowCharacter(player, _jobTable);
        FairyFrame.ShowFairy(player.Look?.Fairy);
        InventoryWindow.ShowPlayer(player);

        Stack.Position = new Vector2(Stack.Position.X, FairyFrame.Visible
            ? FairyFrame.Position.Y + FairyFrame.Size.Y + FairyFrameMarginBottom + StackSeparation
            : PlayerFrame.Position.Y + PlayerFrame.Size.Y + StackSeparation);
    }

    public void ShowParty(IReadOnlyList<PartyRosterMember> members, bool isPlayerLeader)
    {
        PlayerFrame.ShowLeader(isPlayerLeader);

        RemoveLeftFrames(members);

        for (var index = 0; index < members.Count; index++)
        {
            var frame = FindOrAddFrame(members[index].CharacterId);

            PartyFrames.MoveChild(frame, index);
            frame.ShowMember(members[index]);
        }

        PartyBlock.Visible = members.Count > 0;
    }

    public void ShowInventory(CharacterInventory inventory)
    {
        InventoryWindow.ShowInventory(inventory);
    }

    public void RejectBagUnlockCode()
    {
        InventoryWindow.RejectUnlockCode();
    }

    public void ShowItemActionFailure(ItemActionFailure failure)
    {
        Toast.ShowMessage(_localizer.Text(ItemActionFailureText.Describe(failure)));
    }

    public void ShowNpcDialog(NpcDialog dialog)
    {
        NpcDialogWindow.ShowDialog(dialog);
    }

    public void ConfirmNpcDialogAddress(string address)
    {
        NpcDialogWindow.ConfirmAddress(address);
    }

    public void ToggleInventory()
    {
        InventoryWindow.Visible = !InventoryWindow.Visible;
    }

    public void CloseInventory()
    {
        InventoryWindow.Hide();
    }

    public void ShowInvites(IReadOnlyList<PendingInvite> invites)
    {
        while (_inviteCards.Count < invites.Count)
        {
            _inviteCards.Add(AddInviteCard());
        }

        for (var index = 0; index < _inviteCards.Count; index++)
        {
            _inviteCards[index].Visible = index < invites.Count;

            if (index < invites.Count)
            {
                _inviteCards[index].ShowInvite(invites[index]);
            }
        }
    }

    private void RemoveLeftFrames(IReadOnlyList<PartyRosterMember> members)
    {
        var leftIds = _partyFrames.Keys
            .Where(characterId => members.All(member => member.CharacterId != characterId))
            .ToList();

        foreach (var characterId in leftIds)
        {
            var frame = _partyFrames[characterId];

            _partyFrames.Remove(characterId);
            PartyFrames.RemoveChild(frame);
            frame.QueueFree();
        }
    }

    private PartyFrame FindOrAddFrame(uint characterId)
    {
        if (_partyFrames.TryGetValue(characterId, out var frame))
        {
            return frame;
        }

        frame = PartyFrameScene.Instantiate<PartyFrame>();
        frame.Setup(_characterTable, _modelFactory, _rigTable, _itemTable,
            _localizer);

        PartyFrames.AddChild(frame);
        _partyFrames[characterId] = frame;

        return frame;
    }

    private InviteCard AddInviteCard()
    {
        var card = InviteCardScene.Instantiate<InviteCard>();

        card.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        card.Setup(_localizer);
        card.Accepted += inviterId => EmitSignal(SignalName.InviteAccepted, inviterId);
        card.Declined += inviterId => EmitSignal(SignalName.InviteDeclined, inviterId);

        InviteCards.AddChild(card);

        return card;
    }
}
