using System;
using System.Globalization;
using System.Linq;
using Godot;
using OpenPKO.Client.Core;
using OpenPKO.Client.Features.Inventory;
using OpenPKO.Client.UI;
using OpenPKO.Client.UI.Localization;
using OpenPKO.Contracts.Tables.Items;

namespace OpenPKO.Client.Features.NpcShop;

public partial class NpcShopTradeBox : PanelContainer
{
    private const int CellGap = 8;

    private const int LargeStep = 10;

    private PreparedBuy? _buy;

    private PreparedSale? _sale;

    private int _count;

    private int _maximum;

    private long _gold;

    private Localizer _localizer = null!;

    [Signal]
    public delegate void BuyConfirmedEventHandler(int shopItemIndex, int bagSlot, int count);

    [Signal]
    public delegate void SaleConfirmedEventHandler(int bagSlot, int count);

    [Export] public Label VerbLabel { get; set; } = null!;

    [Export] public Label NameLabel { get; set; } = null!;

    [Export] public Control CountFrame { get; set; } = null!;

    [Export] public LineEdit CountEdit { get; set; } = null!;

    [Export] public Button MoreButton { get; set; } = null!;

    [Export] public Button LessButton { get; set; } = null!;

    [Export] public Control PricePerItemRow { get; set; } = null!;

    [Export] public Label PricePerItemAmount { get; set; } = null!;

    [Export] public Label PriceLabel { get; set; } = null!;

    [Export] public Label TotalAmount { get; set; } = null!;

    [Export] public Control DetailRow { get; set; } = null!;

    [Export] public Label DetailLabel { get; set; } = null!;

    [Export] public Label DetailAmount { get; set; } = null!;

    [Export] public Label Shortfall { get; set; } = null!;

    [Export] public Button CancelButton { get; set; } = null!;

    [Export] public Button ConfirmButton { get; set; } = null!;

    public bool IsOpen => Visible;

    public bool IsSelling => _sale != null;

    public PreparedBuy? Buy => _buy;

    public PreparedSale? Sale => _sale;

    public override void _Ready()
    {
        CountEdit.TextChanged += TypeCount;
        CountEdit.TextSubmitted += _ => Confirm();
        CountEdit.GuiInput += StepCountByKey;
        CountFrame.GuiInput += StepCountByWheel;
        MoreButton.Pressed += () => SetCount(_count + 1);
        LessButton.Pressed += () => SetCount(_count - 1);
        CancelButton.Pressed += Close;
        ConfirmButton.Pressed += Confirm;
    }

    public override void _Input(InputEvent received)
    {
        if (!Visible)
        {
            return;
        }

        if (IsOutsideClick(received))
        {
            Close();
        }
        else if (received.IsActionPressed(InputActionName.Cancel)
                 && (CountEdit.HasFocus() || !GetViewport().HasTextFieldFocus()))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    public override void _UnhandledInput(InputEvent received)
    {
        if (!Visible || !received.IsActionPressed(InputActionName.Accept))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Confirm();
    }

    public override void _GuiInput(InputEvent received)
    {
        if (received is InputEventMouseButton)
        {
            AcceptEvent();
        }
    }

    public void Setup(Localizer localizer)
    {
        _localizer = localizer;
    }

    public void OpenBuy(PreparedBuy buy, int? rarity, long gold, Rect2 anchor)
    {
        _buy = buy;
        _sale = null;
        _gold = gold;

        Open(buy.Item, rarity, buy.PricePerItem, buy.MaximumCount, buy.MaximumCount, anchor);
    }

    public void OpenSale(PreparedSale sale, int? rarity, Rect2 anchor)
    {
        _buy = null;
        _sale = sale;

        Open(sale.Item, rarity, sale.PricePerItem, sale.MaximumCount, sale.MaximumCount, anchor);
    }

    public void UpdateTrade(PreparedBuy buy, long gold)
    {
        if (_buy == null)
        {
            return;
        }

        _buy = buy;
        _gold = gold;
        _maximum = Math.Max(1, buy.MaximumCount);
        PricePerItemAmount.Text = FormatAmount(buy.PricePerItem);

        SetCount(_count);
    }

    public void UpdateTrade(PreparedSale sale)
    {
        if (_sale == null)
        {
            return;
        }

        _sale = sale;
        _maximum = Math.Max(1, sale.MaximumCount);
        PricePerItemAmount.Text = FormatAmount(sale.PricePerItem);

        SetCount(_count);
    }

    public void SetGold(long gold)
    {
        _gold = gold;

        if (Visible)
        {
            ShowCount();
        }
    }

    public void Close()
    {
        _buy = null;
        _sale = null;

        Hide();
    }

    private int PricePerItem => _buy?.PricePerItem ?? _sale?.PricePerItem ?? 0;

    private bool IsShort => _buy != null && (long)PricePerItem * _count > _gold;

    private void Open(ItemEntry item, int? rarity, int pricePerItem, int count, int maximum, Rect2 anchor)
    {
        var isStackable = item.MaxStackSize > 1;
        var verbKey = IsSelling ? "npc-shop.trade-box.sell" : "npc-shop.trade-box.buy";

        _localizer.Bind(VerbLabel, Label.PropertyName.Text, verbKey);
        _localizer.Bind(ConfirmButton, Button.PropertyName.Text, verbKey);
        _localizer.Bind(PriceLabel, Label.PropertyName.Text,
            IsSelling ? "npc-shop.trade-box.you-get" : "npc-shop.trade-box.price");

        NameLabel.Text = item.Name;
        NameLabel.ThemeTypeVariation = NpcShopTradeBoxStyle.RarityNames[ItemRarityColors.KeyOf(rarity)];
        PricePerItemAmount.Text = FormatAmount(pricePerItem);
        CountFrame.Visible = isStackable;
        PricePerItemRow.Visible = isStackable;
        PriceLabel.Visible = !isStackable;
        DetailRow.Visible = _buy?.Stock != null || _sale?.SaleTax != null;

        if (DetailRow.Visible)
        {
            _localizer.Bind(DetailLabel, Label.PropertyName.Text,
                IsSelling ? "npc-shop.trade-box.sale-tax" : "npc-shop.trade-box.stock");
        }

        _maximum = Math.Max(1, maximum);
        _count = 0;

        SetCount(count);
        ResetSize();
        Show();
        PlaceNextTo(anchor);

        if (isStackable)
        {
            CountEdit.GrabFocus();
            CountEdit.SelectAll();
        }
        else
        {
            ConfirmButton.GrabFocus();
        }
    }

    private void PlaceNextTo(Rect2 anchor)
    {
        var viewport = GetViewportRect().Size;
        var right = anchor.End.X + CellGap;
        var x = right + Size.X <= viewport.X ? right : anchor.Position.X - CellGap - Size.X;

        GlobalPosition = new Vector2(x, anchor.Position.Y).Clamp(Vector2.Zero, viewport - Size);
    }

    private void SetCount(int count)
    {
        _count = Math.Clamp(count, 1, _maximum);

        var text = _count.ToString(CultureInfo.InvariantCulture);

        if (CountEdit.Text != text)
        {
            CountEdit.Text = text;
            CountEdit.CaretColumn = text.Length;
        }

        ShowCount();
    }

    private void ShowCount()
    {
        var isShort = IsShort;

        MoreButton.Disabled = _count >= _maximum;
        LessButton.Disabled = _count <= 1;
        TotalAmount.Text = FormatAmount((long)PricePerItem * _count);
        TotalAmount.ThemeTypeVariation = isShort ? NpcShopTradeBoxStyle.ShortTotal : NpcShopTradeBoxStyle.Total;
        Shortfall.Visible = isShort;
        ConfirmButton.Disabled = isShort;

        if (_buy?.Stock is { } stock)
        {
            DetailAmount.Text = FormatAmount(stock);
        }
        else if (_sale?.SaleTax is { } tax)
        {
            DetailAmount.Text = FormatAmount((long)tax * _count);
        }
    }

    private void TypeCount(string text)
    {
        var digits = new string(text.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length == 0)
        {
            if (text.Length > 0)
            {
                CountEdit.Text = string.Empty;
            }

            ConfirmButton.Disabled = true;

            return;
        }

        SetCount(int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var count)
            ? count
            : _maximum);
    }

    private void StepCountByKey(InputEvent received)
    {
        if (received is not InputEventKey { Pressed: true } key)
        {
            return;
        }

        int? count = key.Keycode switch
        {
            Key.Up => _count + 1,
            Key.Down => _count - 1,
            Key.Pageup => _count + LargeStep,
            Key.Pagedown => _count - LargeStep,
            Key.Home => 1,
            Key.End => _maximum,
            _ => null,
        };

        if (count is { } next)
        {
            SetCount(next);
            CountEdit.AcceptEvent();
        }
    }

    private void StepCountByWheel(InputEvent received)
    {
        if (received is not InputEventMouseButton { Pressed: true } wheel
            || wheel.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown))
        {
            return;
        }

        var step = wheel.ShiftPressed ? LargeStep : 1;

        SetCount(_count + (wheel.ButtonIndex == MouseButton.WheelUp ? step : -step));
        CountFrame.AcceptEvent();
    }

    private void Confirm()
    {
        if (!Visible || IsShort || ConfirmButton.Disabled)
        {
            return;
        }

        var count = _count;

        if (_buy is { } buy)
        {
            Close();
            EmitSignal(SignalName.BuyConfirmed, buy.ShopItemIndex, buy.BagSlot, count);
        }
        else if (_sale is { } sale)
        {
            Close();
            EmitSignal(SignalName.SaleConfirmed, sale.BagSlot, count);
        }
    }

    private bool IsOutsideClick(InputEvent received)
    {
        if (received is not InputEventMouseButton
            {
                Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle,
            } click || GetGlobalRect().HasPoint(click.Position))
        {
            return false;
        }

        if (GetViewport().FindHoveredBlockingControl() == null)
        {
            GetViewport().SetInputAsHandled();
        }

        return true;
    }

    private static string FormatAmount(long amount)
    {
        return amount.ToString("N0", CultureInfo.InvariantCulture);
    }
}
