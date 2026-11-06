using System.Linq;
using Godot;

namespace Top.Client.Features.Hotbars;

public static class HotbarKeys
{
    private static readonly StringName PageTurnAction = "hotbar_page_next";

    private static readonly StringName[] MainBarActions = Enumerable.Range(1, Hotbar.PageSize)
        .Select(number => new StringName($"hotbar_{number}"))
        .ToArray();

    private static readonly StringName[] SecondBarActions = Enumerable.Range(1, Hotbar.PageSize)
        .Select(number => new StringName($"second_hotbar_{number}"))
        .ToArray();

    public static bool IsPageTurn(InputEvent inputEvent, Viewport viewport)
    {
        return inputEvent.IsActionPressed(PageTurnAction) && !IsTyping(viewport);
    }

    public static int? FindSlot(InputEvent inputEvent, Viewport viewport, Hotbar bar)
    {
        for (var position = 0; position < Hotbar.PageSize; position++)
        {
            if (inputEvent.IsActionPressed(MainBarActions[position]))
            {
                return IsTyping(viewport) ? null : bar.ToMainBarIndex(position);
            }

            if (inputEvent.IsActionPressed(SecondBarActions[position]))
            {
                return IsTyping(viewport) ? null : bar.ToSecondBarIndex(position);
            }
        }

        return null;
    }

    private static bool IsTyping(Viewport viewport)
    {
        return viewport.GuiGetFocusOwner() is LineEdit or TextEdit;
    }
}
