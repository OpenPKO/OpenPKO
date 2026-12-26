using System.Collections.Generic;
using System.Linq;
using GdUnit4;
using Godot;
using OpenPKO.Client.Features.Hud;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Hud;

[TestSuite]
[RequireGodotRuntime]
public class FairyFrameTests
{
    private const string FramePath = "res://Features/Hud/FairyFrame.tscn";

    private const uint PlayerId = 11;

    private const int FairyItemId = 231;

    private const int FairyItemType = 59;

    [TestCase]
    public void The_pointer_over_the_frame_shows_the_item_tooltip_of_the_equipped_fairy()
    {
        var frame = AddFrame(BuildInventory(), BuildPlayer(hasFairy: true));

        frame.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(frame.Tooltip.Visible).IsTrue();
        AssertThat(frame.Tooltip.HoveredTooltip.NameLabel.Text).IsEqual("Fairy of Luck");
        AssertThat(TooltipTexts(frame)).Contains("50 / 100", "1000 / 6480");
    }

    [TestCase]
    public void The_tooltip_of_the_frame_has_no_type_line_description_or_trade_value()
    {
        var frame = AddFrame(BuildInventory(), BuildPlayer(hasFairy: true));

        frame.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(frame.Tooltip.HoveredTooltip.TypeLine.Visible).IsFalse();
        AssertThat(TooltipTexts(frame)).NotContains("A fairy that brings luck.", "Trade value");
    }

    [TestCase]
    public void A_fairy_condition_change_updates_the_open_tooltip()
    {
        var inventory = BuildInventory();
        var frame = AddFrame(inventory, BuildPlayer(hasFairy: true));
        frame.EmitSignal(Control.SignalName.MouseEntered);

        inventory.ChangeFairyCondition(new FairyConditionChangedEvent(PlayerId, FairyItemId, 30, 2_000));
        frame.ShowPlayer(BuildPlayer(hasFairy: true));

        AssertThat(TooltipTexts(frame)).Contains("30 / 100", "2000 / 6480");
    }

    [TestCase]
    public void The_tooltip_hides_when_the_pointer_leaves_the_frame()
    {
        var frame = AddFrame(BuildInventory(), BuildPlayer(hasFairy: true));
        frame.EmitSignal(Control.SignalName.MouseEntered);

        frame.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(frame.Tooltip.Visible).IsFalse();
    }

    [TestCase]
    public void The_tooltip_hides_when_the_fairy_is_removed()
    {
        var frame = AddFrame(BuildInventory(), BuildPlayer(hasFairy: true));
        frame.EmitSignal(Control.SignalName.MouseEntered);

        frame.ShowPlayer(BuildPlayer(hasFairy: false));

        AssertThat(frame.Tooltip.Visible).IsFalse();
    }

    private static List<string> TooltipTexts(FairyFrame frame)
    {
        return frame.Tooltip.HoveredTooltip.Lines.FindChildren("*", nameof(Label), true, false)
            .OfType<Label>()
            .Where(label => !label.IsQueuedForDeletion())
            .Select(label => label.Text)
            .ToList();
    }

    private static CharacterState BuildPlayer(bool hasFairy)
    {
        var fairy = hasFairy ? new Fairy(FairyItemId, null, 10, 50, 100, 1_000, 6_480) : null;

        return new CharacterState(PlayerId, CharacterControlType.Player, 1, "T1", System.Numerics.Vector2.Zero, 0, 0,
            0, 0, string.Empty, string.Empty, 0, 1, 100, 100, 20, 20, 0, 0, 0, 5, 2_500, 0f, null, null, PlayerId,
            "T1")
        {
            Look = new CharacterLook(0, new int[34], fairy),
        };
    }

    private static CharacterInventory BuildInventory()
    {
        var equipment = new BagItem?[34];

        equipment[(int)EquipmentSlot.Fairy] = new BagItem(FairyItemId, 0, 1, 50, 100, 1_000, 6_480, 0, true, true,
            false, 0, 0, 0, new Dictionary<CharacterStat, float>());

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, BuildPlayer(hasFairy: true),
            new BagSync(24, []), false, equipment, [], PlayerId));
    }

    private static FairyFrame AddFrame(CharacterInventory inventory, CharacterState player)
    {
        var frame = GD.Load<PackedScene>(FramePath).Instantiate<FairyFrame>();
        var items = new ItemTable(
        [
            new ItemEntry
            {
                Id = FairyItemId, Name = "Fairy of Luck", TypeId = FairyItemType, MaxStackSize = 1,
                Description = "A fairy that brings luck.", Price = 100,
            },
        ]);
        var itemTypes = new ItemTypeTable([new ItemTypeEntry { Id = FairyItemType, Name = "Fairy" }]);

        frame.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(frame);
        frame.Setup(items,
            new ItemTooltipMapper(items, itemTypes, new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            null!, new Localizer("en"));
        frame.SetInventory(inventory);
        frame.ShowPlayer(player);

        return AutoFree(frame)!;
    }
}
