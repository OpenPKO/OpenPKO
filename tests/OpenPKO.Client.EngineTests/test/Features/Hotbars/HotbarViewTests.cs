using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GdUnit4;
using Godot;
using OpenPKO.Client.EngineTests.Test.Features.Inventory;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.Features.Inventory.Tooltip;
using OpenPKO.Client.Features.Hotbars;
using OpenPKO.Client.Features.Skills;
using OpenPKO.Client.Messages.Inventory.Data;
using OpenPKO.Client.Messages.Play.Data;
using OpenPKO.Client.Messages.Play.Events;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Client.UI.Theming;
using OpenPKO.Contracts;
using OpenPKO.Contracts.Tables.Characters;
using OpenPKO.Contracts.Tables.Items;
using OpenPKO.Contracts.Tables.Skills;
using static GdUnit4.Assertions;

namespace OpenPKO.Client.EngineTests.Test.Features.Hotbars;

[TestSuite]
[RequireGodotRuntime]
public class HotbarViewTests
{
    private const string HotbarViewPath = "res://Features/Hotbars/HotbarView.tscn";

    private const string IconPath = "textures/icons/9011003201.png";

    private const int StrikeId = 101;

    private const int CleaveId = 102;

    private const int GuardId = 103;

    private const int CraftingId = 104;

    private const int PlayerSp = 40;

    private const int AppleItemId = 1847;

    private const int SwordItemId = 1;

    private const int ApplesSlot = 6;

    private const int SwordSlot = 7;

    private const int FreeSlot = 8;

    private const int SwordCell = 5;

    private static readonly ItemTable Items = new(
    [
        new ItemEntry
        {
            Id = AppleItemId, Name = "Apple", TypeId = 31, MaxStackSize = 99, IconPath = "textures/icons/n0275.png",
            Use = new ItemUse { Script = "ItemMedKit", Cooldown = 60f },
        },
        new ItemEntry
        {
            Id = SwordItemId, Name = "Short Sword", TypeId = 1, MaxStackSize = 1, EquipSlots = [9, 6],
            IconPath = "textures/icons/w0001.png",
        },
    ]);

    private static readonly SkillTable Skills = new(
    [
        Skill(StrikeId, "Strike"),
        Skill(CleaveId, "Cleave"),
        Skill(GuardId, "Guard"),
        Skill(CraftingId, "Crafting", showsAsUsable: true),
    ]);

    [TestCase]
    public async Task Two_slots_with_the_same_skill_show_the_same_cooldown_fill_until_the_time_ends()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        var bag = parts.Bag;

        bag.CooldownClock.Start(StrikeId, 60f, DateTime.UtcNow);
        await Settle();

        var first = hotbarView.MainSlots[0].CooldownFill;
        var second = hotbarView.SecondSlots[0].CooldownFill;

        AssertThat(first.Visible).IsTrue();
        AssertThat(first.OffsetTop).IsLess(-40f);
        AssertThat(second.Visible).IsTrue();
        AssertThat(second.OffsetTop).IsEqualApprox(first.OffsetTop, 1f);
        AssertThat(hotbarView.MainSlots[1].CooldownFill.Visible).IsFalse();

        bag.CooldownClock.Stop(StrikeId);
        await Settle();

        AssertThat(first.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_skill_whose_cost_is_above_the_sp_has_the_blue_tint_and_an_equal_cost_has_none()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;

        await Settle();

        AssertThat(hotbarView.MainSlots[1].Icon.SelfModulate)
            .IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.HotbarSlotCellTintLowSp));
        AssertThat(hotbarView.MainSlots[0].Icon.SelfModulate).IsEqual(Colors.White);

        hotbarView.SetPlayer(Player(sp: 100));

        AssertThat(hotbarView.MainSlots[1].Icon.SelfModulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task An_inactive_skill_has_the_grey_of_the_skill_window_unless_it_shows_as_usable()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        var bag = parts.Bag;

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Modify, 0,
            [BagSkillAt(GuardId, 2, isActive: false), BagSkillAt(CraftingId, 1, isActive: false)]));
        await Settle();

        var guard = hotbarView.MainSlots[2].Icon;
        var pixel = ((Texture2D)guard.Texture).GetImage().GetPixel(16, 16);

        AssertThat(guard.SelfModulate).IsEqual(TestTheme.LoadedNavy.Theme.Get(ThemeRegistry.ItemCellIconDisabled));
        AssertThat(pixel.R).IsEqualApprox(pixel.G, 0.01f);
        AssertThat(pixel.G).IsEqualApprox(pixel.B, 0.01f);
        AssertThat(hotbarView.MainSlots[3].Icon.SelfModulate).IsEqual(Colors.White);
    }

    [TestCase]
    public async Task Only_the_armed_slot_has_the_gold_edge_and_the_lighter_art()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        var bar = parts.Bar;

        await Settle();
        bar.Use(0);

        AssertThat(hotbarView.MainSlots[0].Border.ThemeTypeVariation).IsEqual(HotbarSlotCellStyle.ArmedBorder);
        AssertThat(hotbarView.MainSlots[0].Icon.SelfModulate.R).IsGreater(1f);
        AssertThat(hotbarView.SecondSlots[0].Border.ThemeTypeVariation).IsEqual(HotbarSlotCellStyle.Border);

        bar.Use(Hotbar.SecondBarStart);

        AssertThat(hotbarView.MainSlots[0].Border.ThemeTypeVariation).IsEqual(HotbarSlotCellStyle.Border);
        AssertThat(hotbarView.MainSlots[0].Icon.SelfModulate).IsEqual(Colors.White);
        AssertThat(hotbarView.SecondSlots[0].Border.ThemeTypeVariation).IsEqual(HotbarSlotCellStyle.ArmedBorder);
    }

    [TestCase]
    public void The_pointer_on_a_skill_slot_shows_the_skill_tooltip_until_the_pointer_goes()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        var slot = hotbarView.MainSlots[0];

        slot.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(hotbarView.Tooltip.Visible).IsTrue();
        AssertThat(hotbarView.Tooltip.NameLabel.Text).IsEqual("Strike");
        AssertThat(hotbarView.Tooltip.LevelLabel.Text).IsEqual("LV 8 / 10");

        slot.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(hotbarView.Tooltip.Visible).IsFalse();

        hotbarView.MainSlots[5].EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(hotbarView.Tooltip.Visible).IsFalse();
        AssertThat(hotbarView.ItemTooltip.Visible).IsFalse();
    }

    [TestCase]
    public void The_pointer_on_an_item_slot_shows_the_item_tooltip_until_the_pointer_goes()
    {
        var hotbarView = AddHotbarView().HotbarView;
        var slot = hotbarView.MainSlots[SwordSlot];

        slot.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(hotbarView.ItemTooltip.Visible).IsTrue();
        AssertThat(hotbarView.ItemTooltip.HoveredTooltip.NameLabel.Text).IsEqual("Short Sword");
        AssertThat(hotbarView.Tooltip.Visible).IsFalse();

        slot.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(hotbarView.ItemTooltip.Visible).IsFalse();
    }

    [TestCase]
    public async Task The_bar_in_every_slot_state_adds_no_theme_override_other_than_spacing()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        var bag = parts.Bag;
        var bar = parts.Bar;
        var sceneOverrides = ThemeOverrides.BelowExceptSpacing(hotbarView);

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Modify, 0,
            [BagSkillAt(GuardId, 2, isActive: false)]));
        bag.CooldownClock.Start(StrikeId, 60f, DateTime.UtcNow);
        bar.Use(0);
        await Settle();

        var added = ThemeOverrides.BelowExceptSpacing(hotbarView).Except(sceneOverrides).ToList();

        AssertThat(added).OverrideFailureMessage($"The bar adds {string.Join(", ", added)}").IsEmpty();
    }

    [TestCase]
    public async Task An_item_slot_shows_the_bag_cell_art_size_the_total_count_from_2_and_the_item_cooldown_fill()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;

        await Settle();

        var apples = hotbarView.MainSlots[ApplesSlot];
        var sword = hotbarView.MainSlots[SwordSlot];

        AssertThat(apples.Icon.Texture).IsNotNull();
        AssertThat(apples.Icon.Size).IsEqual(new Vector2(32, 32));
        AssertThat(hotbarView.MainSlots[0].Icon.Size).IsEqual(new Vector2(44, 44));
        AssertThat(apples.Count.Text).IsEqual("15");
        AssertThat(sword.Count.Text).IsEmpty();
        AssertThat(hotbarView.MainSlots[0].Count.Text).IsEmpty();
        AssertThat(apples.CooldownFill.Visible).IsFalse();

        parts.Inventory.UseBagItem(0, Items, DateTime.UtcNow);
        await Settle();

        AssertThat(apples.CooldownFill.Visible).IsTrue();
        AssertThat(apples.CooldownFill.OffsetTop).IsLess(-40f);
        AssertThat(sword.CooldownFill.Visible).IsFalse();
    }

    [TestCase]
    public async Task A_bag_item_dropped_on_a_slot_goes_on_it_and_the_other_item_sources_are_refused()
    {
        var parts = AddHotbarView();
        var hotbarView = parts.HotbarView;
        await Settle();

        var target = hotbarView.MainSlots[FreeSlot].GetGlobalRect().GetCenter();

        await ForceDrag(hotbarView, new DragPayload { Source = DragSource.TemporaryBag, Slot = 0 }, target);
        await ForceDrag(hotbarView, new DragPayload { Source = DragSource.Equipment, Slot = 0 }, target);
        await ForceDrag(hotbarView, 0, target);

        AssertThat(parts.Bar.Slots[FreeSlot]).IsEqual(HotbarSlot.Empty);

        await ForceDrag(hotbarView, new DragPayload { Source = DragSource.Bag, Slot = SwordCell }, target);

        AssertThat(parts.Bar.Slots[FreeSlot]).IsEqual(new HotbarSlot(HotbarSlotType.Item, SwordCell));
        AssertThat(parts.Inventory.Bag[SwordCell]?.ItemId).IsEqual(SwordItemId);
    }

    private static async Task ForceDrag(Control owner, Variant data, Vector2 target)
    {
        var viewport = owner.GetViewport();
        var start = new Vector2(4, 4);

        await MoveMouse(viewport, start, start, 0);

        owner.ForceDrag(data, new Control());

        await MoveMouse(viewport, start, target, MouseButtonMask.Left);
        await MoveMouse(viewport, target, target, MouseButtonMask.Left);

        viewport.PushInput(new InputEventMouseButton
        {
            Position = target, GlobalPosition = target, ButtonIndex = MouseButton.Left, Pressed = false,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task MoveMouse(Viewport viewport, Vector2 from, Vector2 to, MouseButtonMask mask)
    {
        viewport.PushInput(new InputEventMouseMotion
        {
            Position = to, GlobalPosition = to, Relative = to - from, ButtonMask = mask,
        }, true);
        await ISceneRunner.SyncProcessFrame;
    }

    private static async Task Settle()
    {
        for (var frame = 0; frame < 4; frame++)
        {
            await ISceneRunner.SyncProcessFrame;
        }
    }

    private static HotbarViewParts AddHotbarView()
    {
        var bag = new SkillBag();

        bag.Change(new SkillBagChangedEvent(1, SkillBagSyncType.Initial, 0,
        [
            BagSkillAt(StrikeId, 8, spCost: PlayerSp),
            BagSkillAt(CleaveId, 3, spCost: PlayerSp + 1),
            BagSkillAt(GuardId, 2),
            BagSkillAt(CraftingId, 1),
        ]));

        var armed = new ArmedSkill();
        var inventory = BuildInventory(new BagSlot(0, BuildItem(AppleItemId, 10)), new BagSlot(3, BuildItem(AppleItemId, 5)),
            new BagSlot(SwordCell, BuildItem(SwordItemId, 1)));
        var bar = new Hotbar(Skills, bag, armed, skillId => armed.Arm(Skills.Single(skill => skill.Id == skillId)),
            Items, inventory, (_, _) => { }, _ => { });
        var slots = Enumerable.Repeat(HotbarSlot.Empty, Hotbar.SlotCount).ToArray();

        slots[0] = new HotbarSlot(HotbarSlotType.FightSkill, StrikeId);
        slots[1] = new HotbarSlot(HotbarSlotType.FightSkill, CleaveId);
        slots[2] = new HotbarSlot(HotbarSlotType.FightSkill, GuardId);
        slots[3] = new HotbarSlot(HotbarSlotType.LifeSkill, CraftingId);
        slots[ApplesSlot] = new HotbarSlot(HotbarSlotType.Item, 0);
        slots[SwordSlot] = new HotbarSlot(HotbarSlotType.Item, SwordCell);
        slots[Hotbar.SecondBarStart] = new HotbarSlot(HotbarSlotType.FightSkill, StrikeId);
        bar.Load(1, slots);

        var hotbarView = GD.Load<PackedScene>(HotbarViewPath).Instantiate<HotbarView>();

        hotbarView.Theme = TestTheme.Navy;
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(hotbarView);
        hotbarView.Setup(bar, Skills,
            new ItemTooltipMapper(new ItemTable([]), new ItemTypeTable([]), new ItemPrefixTable([]), new GemTable([]),
                new FairySkillTable([]), new JobTable([]), new CharacterTable([])),
            TestContent.ServerContent.TextureCache, new Localizer("en"));
        hotbarView.SetPlayer(Player(PlayerSp));

        return new HotbarViewParts(AutoFree(hotbarView)!, bag, bar, inventory);
    }

    private static CharacterInventory BuildInventory(params BagSlot[] bag)
    {
        var player = Player(PlayerSp);

        return new CharacterInventory(new MapEnteredEvent("garner", EnterType.Carry, player, new BagSync(24, bag),
            false, new BagItem?[34], [], player.WorldId));
    }

    private static BagItem BuildItem(int itemId, int count)
    {
        return new BagItem(itemId, 0, count, 0, 0, 0, 0, 0, true, true, false, 0, 0, 0,
            new Dictionary<CharacterStat, float>());
    }

    private static BagSkill BagSkillAt(int skillId, int level, int spCost = 0, bool isActive = true)
    {
        return new BagSkill(skillId, isActive, level, spCost, 0, 0, 0f, CastArea.None);
    }

    private static SkillEntry Skill(int id, string name, bool showsAsUsable = false)
    {
        return new SkillEntry
        {
            Id = id, Name = name, IconPath = IconPath, Category = SkillCategory.Fight, Type = SkillType.Active,
            MaxLevel = 10, IsPlayerUpgradable = true, RequiredJobIds = [], ShowsAsUsable = showsAsUsable,
        };
    }

    private static CharacterState Player(int sp)
    {
        return new CharacterState(1, CharacterControlType.Player, 1, "Sailor", System.Numerics.Vector2.Zero, 0, 0, 0,
            0, string.Empty, string.Empty, 0, 30, 100, 100, sp, 100, 4, 0, 0, 0, 0, 4.8f, null, null, 0,
            string.Empty);
    }

    private record HotbarViewParts(HotbarView HotbarView, SkillBag Bag, Hotbar Bar, CharacterInventory Inventory);
}
